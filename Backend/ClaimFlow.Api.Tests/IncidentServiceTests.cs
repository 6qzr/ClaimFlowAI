using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimFlow.Api.Tests;

// Runs the service against a real (in-memory SQLite) database, so the unique indexes
// and the ownership query are tested the way they run, not against a fake.
public class IncidentServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public IncidentServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    // Same naming as Program.cs, so check constraints and raw SQL written with
    // snake_case column names work here too.
    private ClaimFlowContext NewContext() =>
        new SqliteClaimFlowContext(new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options);

    // SQLite can't compare or sort DateTimeOffset values, so the expiry query would not
    // translate (see "SQLite Database Provider - Limitations" in the EF Core docs). Storing
    // them as numbers with a value converter, in the test database only, works around it;
    // PostgreSQL needs nothing.
    private class SqliteClaimFlowContext(DbContextOptions<ClaimFlowContext> options) : ClaimFlowContext(options)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    // Seeded policies (Data/IdentitySeed.cs): AMN-POL-0001 is Ahmed's, AMN-POL-0004 the company's.
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004");

    private static readonly Guid Policy5 = Guid.Parse("40000000-0000-0000-0000-000000000005");
    private static readonly Guid Camry = Guid.Parse("30000000-0000-0000-0000-000000000001");
    private static readonly Guid Patrol = Guid.Parse("30000000-0000-0000-0000-000000000002");
    private static readonly Guid Hilux = Guid.Parse("30000000-0000-0000-0000-000000000004");

    private IncidentService ServiceFor(string customerId, Guid? policyId = null) =>
        Service(new FixedCustomer(customerId, policyId));

    private IncidentService Service(FixedCustomer customer) =>
        new(new IncidentRepository(NewContext()), customer, customer);

    // Ahmed after Option A: his Camry (AMN-POL-0001) and his Patrol (AMN-POL-0005, lapsed in 2025).
    private IncidentService Ahmed() =>
        Service(new FixedCustomer("customer:ahmed") { Cars = [Camry, Patrol], Policies = [Policy1, Policy5] });

    // A signed-in customer without a database session. Option A by default (no PolicyId).
    // Any incident date before 2026 has no policy in force, so the flag is easy to predict;
    // nor has AMN-POL-0005, which lapsed at the end of 2025.
    // MayChoose: a policy an Option A customer may put on the draft later.
    // Cars and Policies: what T1's scope rules let this customer see.
    private record FixedCustomer(string Id, Guid? PolicyId = null, Guid? MayChoose = null) : ICurrentCustomer, ICustomerVehicles
    {
        public List<Guid> Cars { get; init; } = [];
        public List<Guid> Policies { get; init; } = [];

        public Task<bool> CanSeePolicyAsync(Guid policyId) => Task.FromResult(policyId == (MayChoose ?? PolicyId));

        public Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate) =>
            Task.FromResult(incidentDate.Year < 2026 || policyId == Policy5 ? SessionCustomer.NoActivePolicy : null);

        public Task<List<Guid>> ListVehicleIdsAsync() => Task.FromResult(Cars);

        public Task<List<Guid>> ListPolicyIdsAsync() => Task.FromResult(Policies);
    }

    [Fact]
    public async Task New_draft_starts_with_three_unknown_facts()
    {
        var draft = await ServiceFor("customer-a").CreateDraftAsync();

        Assert.Equal("Draft", draft.Status);
        Assert.Equal(["incident_date", "location", "description"], draft.Facts.Select(f => f.Name));
        Assert.All(draft.Facts, f =>
        {
            Assert.Equal("Unknown", f.State);
            Assert.Null(f.Value);
        });
    }

    [Fact]
    public async Task Draft_can_be_resumed_by_its_owner()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        var resumed = await ServiceFor("customer-a").GetDraftAsync(created.Id);

        Assert.NotNull(resumed);
        Assert.Equal(created.Id, resumed.Id);
    }

    [Fact]
    public async Task Another_customer_cannot_see_or_change_the_draft()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();
        var other = ServiceFor("customer-b");

        Assert.Null(await other.GetDraftAsync(created.Id));
        Assert.Null(await other.AddMessageAsync(created.Id, "hello"));
        Assert.Null(await other.SetFactAsync(created.Id, "location", "Muscat"));
    }

    [Fact]
    public async Task Messages_are_numbered_in_order()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        await ServiceFor("customer-a").AddMessageAsync(created.Id, "A car hit mine");
        var draft = await ServiceFor("customer-a").AddMessageAsync(created.Id, "  It was parked  ");

        Assert.NotNull(draft);
        Assert.Equal([1, 2], draft.Messages.Select(m => m.Seq));
        Assert.Equal("It was parked", draft.Messages[1].Text);
    }

    [Fact]
    public async Task Typed_fact_is_confirmed_and_clearing_it_makes_it_unknown()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        var typed = await ServiceFor("customer-a").SetFactAsync(created.Id, "location", "City Centre Muscat");
        var location = typed!.Facts.Single(f => f.Name == "location");
        Assert.Equal(("City Centre Muscat", "Confirmed", "Customer"), (location.Value, location.State, location.Source));

        var cleared = await ServiceFor("customer-a").SetFactAsync(created.Id, "location", null);
        location = cleared!.Facts.Single(f => f.Name == "location");
        Assert.Equal((null, "Unknown"), (location.Value, location.State));
    }

    [Fact]
    public async Task Draft_without_activity_for_30_days_has_expired()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();
        await SetLastActivityAsync(created.Id, DateTimeOffset.UtcNow.AddDays(-31));

        var service = ServiceFor("customer-a");
        Assert.Null(await service.GetDraftAsync(created.Id));
        Assert.Null(await service.AddMessageAsync(created.Id, "still there?"));
    }

    [Fact]
    public async Task Open_drafts_list_only_the_callers_active_drafts_newest_first()
    {
        var a = ServiceFor("customer-a");
        var older = await a.CreateDraftAsync();
        var newer = await a.CreateDraftAsync();
        var expired = await a.CreateDraftAsync();
        await ServiceFor("customer-b").CreateDraftAsync();
        await SetLastActivityAsync(older.Id, DateTimeOffset.UtcNow.AddHours(-2));
        await SetLastActivityAsync(expired.Id, DateTimeOffset.UtcNow.AddDays(-31));
        await ServiceFor("customer-a").SetFactAsync(newer.Id, "description", "Hit while parked");

        var list = await ServiceFor("customer-a").ListDraftsAsync();

        Assert.Equal([newer.Id, older.Id], list.Select(d => d.Id));
        Assert.Equal(["Hit while parked", null], list.Select(d => d.Description));
    }

    [Fact]
    public async Task Customer_without_drafts_gets_an_empty_list()
    {
        Assert.Empty(await ServiceFor("customer-c").ListDraftsAsync());
    }

    private async Task SetLastActivityAsync(Guid id, DateTimeOffset when)
    {
        using var db = NewContext();
        var claim = await db.Claims.SingleAsync(c => c.Id == id);
        claim.LastActivityAt = when;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Option_b_draft_starts_on_the_signed_in_policy()
    {
        var draft = await ServiceFor("policy:company", Policy4).CreateDraftAsync();

        Assert.Equal(Policy4, draft.PolicyId);
        Assert.Equal(Policy4, (await ServiceFor("policy:company", Policy4).ListDraftsAsync()).Single().PolicyId);
    }

    [Fact]
    public async Task Option_a_draft_starts_without_a_policy()
    {
        var draft = await ServiceFor("customer:ahmed").CreateDraftAsync();

        Assert.Null(draft.PolicyId);
    }

    [Fact]
    public async Task Customer_can_choose_one_of_their_policies()
    {
        var draft = await ServiceFor("customer:ahmed", Policy1).CreateDraftAsync();

        var updated = await ServiceFor("customer:ahmed", Policy1).SetPolicyAsync(draft.Id, Policy1);

        Assert.Equal(Policy1, updated!.PolicyId);
    }

    [Fact]
    public async Task A_policy_the_session_cannot_see_is_refused_and_nothing_changes()
    {
        var draft = await ServiceFor("customer:ahmed").CreateDraftAsync();

        // The fake session sees no policy, so Policy4 (the company's) is outside its scope.
        Assert.Null(await ServiceFor("customer:ahmed").SetPolicyAsync(draft.Id, Policy4));
        Assert.Null((await ServiceFor("customer:ahmed").GetDraftAsync(draft.Id))!.PolicyId);
    }

    [Fact]
    public async Task Choosing_a_policy_on_someone_elses_draft_is_not_found()
    {
        var draft = await ServiceFor("customer:ahmed").CreateDraftAsync();

        Assert.Null(await ServiceFor("customer:salim", Policy1).SetPolicyAsync(draft.Id, Policy1));
    }

    // Today is 23 Dec 2026 in these cases, so the rule doesn't depend on the clock.
    [Theory]
    [InlineData("2026-12-23", null)]
    [InlineData("2026-12-20", null)]
    [InlineData("2026-12-24", "The incident date can't be after today.")]
    [InlineData("2026-02-31", "The incident date must be a real date written YYYY-MM-DD.")]
    [InlineData("yesterday", "The incident date must be a real date written YYYY-MM-DD.")]
    public void Refuses_an_incident_date_that_is_not_real_or_after_today(string value, string? problem)
    {
        Assert.Equal(problem, IncidentService.IncidentDateProblem(value, new DateOnly(2026, 12, 23)));
    }

    [Fact]
    public async Task Checks_the_policy_again_whenever_the_incident_date_changes()
    {
        var service = ServiceFor("policy:4", Policy4);
        var draft = await service.CreateDraftAsync();
        Assert.Null(draft.PolicyFlag);

        var before = await service.SetFactAsync(draft.Id, "incident_date", "2025-06-01");
        Assert.Equal(SessionCustomer.NoActivePolicy, before!.PolicyFlag);

        var corrected = await service.SetFactAsync(draft.Id, "incident_date", "2026-12-20");
        Assert.Null(corrected!.PolicyFlag);
    }

    [Fact]
    public async Task Checks_the_policy_once_it_is_chosen_after_the_date()
    {
        var service = Service(new FixedCustomer("customer:ahmed", MayChoose: Policy1));
        var draft = await service.CreateDraftAsync();
        var dated = await service.SetFactAsync(draft.Id, "incident_date", "2025-06-01");
        Assert.Null(dated!.PolicyFlag); // no policy yet, nothing to check

        var chosen = await service.SetPolicyAsync(draft.Id, Policy1);

        Assert.Equal(SessionCustomer.NoActivePolicy, chosen!.PolicyFlag);
    }

    [Fact]
    public async Task Lists_switched_on_categories_with_other_uncertain_last()
    {
        using (var db = NewContext())
        {
            (await db.ClaimCategories.FindAsync("flood"))!.IsActive = false;
            await db.SaveChangesAsync();
        }

        var categories = await ServiceFor("customer-a").ListCategoriesAsync();

        Assert.DoesNotContain(categories, c => c.Code == "flood");
        Assert.Equal("other_uncertain", categories[^1].Code);
        Assert.Equal(new CategoryResponse("fire", "Fire"), categories[0]);
    }

    [Fact]
    public async Task Saves_the_components_and_replaces_them_when_the_customer_changes_their_mind()
    {
        var service = ServiceFor("customer-a");
        var draft = await service.CreateDraftAsync();

        var first = await service.SetComponentsAsync(draft.Id, ["windscreen", "theft", "windscreen"]);
        Assert.Equal(["theft", "windscreen"], first!.Components.Order());

        var changed = await ServiceFor("customer-a").SetComponentsAsync(draft.Id, ["windscreen", "fire"]);
        Assert.Equal(["fire", "windscreen"], changed!.Components.Order());

        var resumed = await ServiceFor("customer-a").GetDraftAsync(draft.Id);
        Assert.Equal(["fire", "windscreen"], resumed!.Components.Order());
    }

    [Fact]
    public async Task Components_of_someone_elses_draft_are_not_changed()
    {
        var draft = await ServiceFor("customer-a").CreateDraftAsync();

        Assert.Null(await ServiceFor("customer-b").SetComponentsAsync(draft.Id, ["fire"]));
    }

    [Theory]
    [InlineData("", "Choose at least one thing that was damaged.")]
    [InlineData("windscreen,boat", "Unknown claim category: boat.")]
    [InlineData("windscreen,other_uncertain", null)]
    public void Refuses_an_empty_or_unknown_component_list(string codes, string? problem)
    {
        var list = codes.Split(',', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(problem, IncidentService.ComponentsProblem(list, ["windscreen", "other_uncertain"]));
    }

    // A draft for this customer with its incident date already confirmed.
    private async Task<Guid> DraftOn(string customerId, Guid? policyId, string date)
    {
        var service = ServiceFor(customerId, policyId);
        var draft = await service.CreateDraftAsync();
        await service.SetFactAsync(draft.Id, "incident_date", date);
        await service.SetFactAsync(draft.Id, "description", $"crash on {date}");
        return draft.Id;
    }

    [Fact]
    public async Task Own_claim_on_the_same_car_within_two_days_is_a_possible_duplicate()
    {
        var earlier = await DraftOn("policy-1", Policy1, "2026-12-20");
        var current = await DraftOn("policy-1", Policy1, "2026-12-22");

        var duplicates = await ServiceFor("policy-1", Policy1).FindPossibleDuplicatesAsync(current);

        var duplicate = Assert.Single(duplicates!);
        Assert.Equal(earlier, duplicate.Id);
        Assert.Equal("Draft", duplicate.Status);
        Assert.Null(duplicate.Reference);
        Assert.Equal("2026-12-20", duplicate.IncidentDate);
        Assert.Equal("crash on 2026-12-20", duplicate.Description);
    }

    [Fact]
    public async Task Claims_further_apart_or_on_another_car_are_not_duplicates()
    {
        await DraftOn("customer-a", Policy1, "2026-12-19");  // three days before
        await DraftOn("customer-a", Policy4, "2026-12-22");  // the company's Hilux, not the Camry
        var current = await DraftOn("customer-a", Policy1, "2026-12-22");

        var duplicates = await ServiceFor("customer-a", Policy1).FindPossibleDuplicatesAsync(current);

        Assert.Empty(duplicates!);
    }

    [Fact]
    public async Task Another_customers_claim_is_never_shown()
    {
        await DraftOn("customer-b", Policy1, "2026-12-22");
        var current = await DraftOn("customer-a", Policy1, "2026-12-22");

        var duplicates = await ServiceFor("customer-a", Policy1).FindPossibleDuplicatesAsync(current);

        Assert.Empty(duplicates!);
    }

    [Fact]
    public async Task A_claim_without_a_policy_yet_may_be_the_same_car()
    {
        var earlier = await DraftOn("customer-a", null, "2026-12-21");
        var current = await DraftOn("customer-a", Policy1, "2026-12-22");

        var duplicates = await ServiceFor("customer-a").FindPossibleDuplicatesAsync(current);

        Assert.Equal(earlier, Assert.Single(duplicates!).Id);
    }

    [Fact]
    public async Task A_sent_claim_is_shown_with_its_reference()
    {
        var sent = await DraftOn("customer-a", Policy1, "2026-12-22");
        using (var db = NewContext())
        {
            var claim = await db.Claims.SingleAsync(c => c.Id == sent);
            claim.Status = Enums.ClaimStatus.Received;
            claim.Reference = "AMN-2026-000001";
            await db.SaveChangesAsync();
        }
        var current = await DraftOn("customer-a", Policy1, "2026-12-22");

        var duplicate = Assert.Single((await ServiceFor("customer-a").FindPossibleDuplicatesAsync(current))!);

        Assert.Equal("Received", duplicate.Status);
        Assert.Equal("AMN-2026-000001", duplicate.Reference);
    }

    // A claim stays open through the supervisor and department workflow (#182) until it is
    // Resolved or Closed. Old activity doesn't matter once it is sent: only drafts expire.
    [Theory]
    [InlineData(Enums.ClaimStatus.SupervisorReview, true)]
    [InlineData(Enums.ClaimStatus.DepartmentalProcessing, true)]
    [InlineData(Enums.ClaimStatus.AwaitingInformation, true)]
    [InlineData(Enums.ClaimStatus.Resolved, false)]
    [InlineData(Enums.ClaimStatus.Closed, false)]
    public async Task A_claim_counts_until_it_is_resolved_or_closed(Enums.ClaimStatus status, bool listed)
    {
        var sent = await DraftOn("customer-a", Policy1, "2026-12-22");
        using (var db = NewContext())
        {
            var claim = await db.Claims.SingleAsync(c => c.Id == sent);
            claim.Status = status;
            claim.Reference = "AMN-2026-000001";
            claim.LastActivityAt = DateTimeOffset.UtcNow.AddDays(-60);
            await db.SaveChangesAsync();
        }
        var current = await DraftOn("customer-a", Policy1, "2026-12-22");

        var duplicates = await ServiceFor("customer-a").FindPossibleDuplicatesAsync(current);

        Assert.Equal(listed, duplicates!.Any(d => d.Id == sent));
    }

    [Fact]
    public async Task No_duplicates_while_the_date_is_unknown_and_none_for_someone_elses_draft()
    {
        await DraftOn("customer-a", Policy1, "2026-12-22");
        var undated = await ServiceFor("customer-a", Policy1).CreateDraftAsync();

        Assert.Empty((await ServiceFor("customer-a").FindPossibleDuplicatesAsync(undated.Id))!);
        Assert.Null(await ServiceFor("customer-b").FindPossibleDuplicatesAsync(undated.Id));
    }

    [Fact]
    public async Task Coverage_uses_the_product_in_force_on_the_incident_date()
    {
        // AMN-POL-0001 was Standard until 30 Sep 2026, then Comprehensive.
        var service = ServiceFor("policy-1", Policy1);
        var current = await DraftOn("policy-1", Policy1, "2026-12-22");
        await service.SetComponentsAsync(current, ["windscreen", "roadside_assistance", "other_uncertain"]);
        var older = await DraftOn("policy-1", Policy1, "2026-08-01");
        await service.SetComponentsAsync(older, ["windscreen", "theft"]);

        var now = await service.CheckCoverageAsync(current);
        var then = await service.CheckCoverageAsync(older);

        Assert.Equal("comprehensive", now!.ProductCode);
        Assert.Equal(["roadside_assistance"], now.NotCovered);  // never "other_uncertain" (BR-COV-03)
        Assert.Equal("standard", then!.ProductCode);
        Assert.Equal(["windscreen"], then.NotCovered);
    }

    [Fact]
    public async Task No_coverage_warning_without_a_policy_or_a_version_that_day()
    {
        var noPolicy = await DraftOn("customer-a", null, "2026-12-22");
        await ServiceFor("customer-a").SetComponentsAsync(noPolicy, ["flood"]);
        var noVersion = await DraftOn("policy-1", Policy1, "2026-01-15");
        await ServiceFor("policy-1", Policy1).SetComponentsAsync(noVersion, ["flood"]);

        var a = await ServiceFor("customer-a").CheckCoverageAsync(noPolicy);
        var b = await ServiceFor("policy-1", Policy1).CheckCoverageAsync(noVersion);

        Assert.Null(a!.ProductCode);
        Assert.Empty(a.NotCovered);
        Assert.Null(b!.ProductCode);
        Assert.Empty(b.NotCovered);
        Assert.Null(await ServiceFor("customer-b").CheckCoverageAsync(noPolicy));
    }

    [Theory]
    [InlineData("basic", "third_party_damage,fire,windscreen", "fire,windscreen")]
    [InlineData("premium", "roadside_assistance,flood", "")]
    [InlineData("unknown_product", "fire", "")]
    public void Coverage_table_follows_BR_COV_02(string product, string chosen, string notCovered)
    {
        var expected = notCovered.Split(',', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(expected, CoverageTable.NotCovered(product, chosen.Split(',')));
    }

    [Fact]
    public async Task Choosing_the_car_picks_the_policy_that_covers_it()
    {
        var service = Ahmed();
        var draft = await service.CreateDraftAsync();
        await service.SetFactAsync(draft.Id, "incident_date", "2026-12-22");

        var chosen = await service.SetVehicleAsync(draft.Id, Camry);

        Assert.Equal(Camry, chosen!.VehicleId);
        Assert.Equal(Policy1, chosen.PolicyId);
        Assert.Null(chosen.PolicyFlag);
    }

    [Fact]
    public async Task A_car_whose_policy_was_not_in_force_is_flagged_not_blocked()
    {
        // The Patrol's only policy ended on 31 Dec 2025 (BR-POL-03).
        var service = Ahmed();
        var draft = await service.CreateDraftAsync();
        await service.SetFactAsync(draft.Id, "incident_date", "2026-12-22");

        var chosen = await service.SetVehicleAsync(draft.Id, Patrol);

        Assert.Equal(Policy5, chosen!.PolicyId);
        Assert.Equal(SessionCustomer.NoActivePolicy, chosen.PolicyFlag);
    }

    [Fact]
    public async Task A_car_the_customer_may_not_see_is_not_found()
    {
        var service = Ahmed();
        var draft = await service.CreateDraftAsync();

        Assert.Null(await service.SetVehicleAsync(draft.Id, Hilux));
        Assert.Null(await ServiceFor("customer-b").SetVehicleAsync(draft.Id, Camry));
    }

    [Fact]
    public async Task Duplicates_on_Ahmeds_other_car_are_no_longer_flagged()
    {
        var service = Ahmed();
        var patrol = await service.CreateDraftAsync();
        await service.SetFactAsync(patrol.Id, "incident_date", "2026-12-21");
        await service.SetVehicleAsync(patrol.Id, Patrol);
        var camry = await service.CreateDraftAsync();
        await service.SetFactAsync(camry.Id, "incident_date", "2026-12-22");
        await service.SetVehicleAsync(camry.Id, Camry);

        Assert.Empty((await service.FindPossibleDuplicatesAsync(camry.Id))!);
    }

    // BR-INC-08: the AI component suggestion. The advisor is faked; CI never calls a real model.
    private class FakeAdvisor(params AdvisorScore[] scores) : IComponentAdvisor
    {
        public bool Down { get; init; }
        public int Calls { get; private set; }
        public string? LastDescription { get; private set; }
        public List<string> LastCodes { get; private set; } = [];

        public Task<AdvisorAnswer?> SuggestAsync(string description, IReadOnlyList<(string Code, string Name)> categories)
        {
            Calls++;
            LastDescription = description;
            LastCodes = categories.Select(c => c.Code).ToList();
            return Task.FromResult(Down ? null : new AdvisorAnswer(scores, "fake"));
        }
    }

    private ComponentSuggestionService Suggestions(string customerId, IComponentAdvisor advisor) =>
        new(new IncidentRepository(NewContext()), new FixedCustomer(customerId), advisor);

    private async Task<Guid> DraftDescribed(string customerId, string? description = "Someone cracked my windscreen")
    {
        var draft = await ServiceFor(customerId).CreateDraftAsync();
        if (description != null)
        {
            await ServiceFor(customerId).SetFactAsync(draft.Id, "description", description);
        }
        return draft.Id;
    }

    private void SetThreshold(string value)
    {
        using var db = NewContext();
        db.Settings.Single(s => s.Key == ComponentSuggestionService.ThresholdSetting).Value = value;
        db.SaveChanges();
    }

    [Fact]
    public async Task Suggestions_keep_offered_codes_above_the_threshold_strongest_first()
    {
        var id = await DraftDescribed("customer-a");
        var advisor = new FakeAdvisor(
            new AdvisorScore("own_vehicle_damage", 0.7m), new AdvisorScore("windscreen", 0.95m),
            new AdvisorScore("flood", 0.59m),                 // below 0.6: not shown
            new AdvisorScore("approve_claim", 1m),            // not a category: dropped
            new AdvisorScore("other_uncertain", 0.9m),        // never suggested
            new AdvisorScore("windscreen", 0.2m));            // repeated: highest kept

        var (outcome, response) = await Suggestions("customer-a", advisor).SuggestAsync(id);

        Assert.Equal(ComponentSuggestionService.Outcome.Ok, outcome);
        Assert.True(response!.Available);
        Assert.Equal(["windscreen", "own_vehicle_damage"], response.Suggestions.Select(s => s.Code));
        Assert.Equal("Windscreen", response.Suggestions[0].Name);
        Assert.Equal("Someone cracked my windscreen", advisor.LastDescription);
        Assert.DoesNotContain("other_uncertain", advisor.LastCodes);
    }

    [Fact]
    public async Task At_most_three_suggestions_are_shown()
    {
        var id = await DraftDescribed("customer-a");
        var advisor = new FakeAdvisor(new AdvisorScore("windscreen", 0.9m), new AdvisorScore("theft", 0.8m), new AdvisorScore("fire", 0.7m), new AdvisorScore("flood", 0.65m));

        var (_, response) = await Suggestions("customer-a", advisor).SuggestAsync(id);

        Assert.Equal(["windscreen", "theft", "fire"], response!.Suggestions.Select(s => s.Code));
    }

    [Fact]
    public async Task The_threshold_setting_is_read_on_every_call()
    {
        var id = await DraftDescribed("customer-a");
        var advisor = new FakeAdvisor(new AdvisorScore("windscreen", 0.9m), new AdvisorScore("own_vehicle_damage", 0.7m));
        SetThreshold("0.8");

        var (_, response) = await Suggestions("customer-a", advisor).SuggestAsync(id);

        Assert.Equal(["windscreen"], response!.Suggestions.Select(s => s.Code));
    }

    [Fact]
    public async Task AI_down_gives_no_suggestions_and_no_error()
    {
        var id = await DraftDescribed("customer-a");

        var (outcome, response) = await Suggestions("customer-a", new FakeAdvisor { Down = true }).SuggestAsync(id);

        Assert.Equal(ComponentSuggestionService.Outcome.Ok, outcome);
        Assert.False(response!.Available);
        Assert.Empty(response.Suggestions);
    }

    [Fact]
    public async Task The_same_description_reuses_the_saved_answer_and_a_new_one_asks_again()
    {
        var id = await DraftDescribed("customer-a");
        var advisor = new FakeAdvisor(new AdvisorScore("windscreen", 0.9m));

        await Suggestions("customer-a", advisor).SuggestAsync(id);
        var (_, again) = await Suggestions("customer-a", advisor).SuggestAsync(id);
        Assert.Equal(1, advisor.Calls);
        Assert.Equal(["windscreen"], again!.Suggestions.Select(s => s.Code));

        await ServiceFor("customer-a").SetFactAsync(id, "description", "My car was stolen");
        await Suggestions("customer-a", advisor).SuggestAsync(id);
        Assert.Equal(2, advisor.Calls);
    }

    [Fact]
    public async Task No_description_is_a_conflict_and_someone_elses_draft_is_not_found()
    {
        var empty = await DraftDescribed("customer-a", description: null);
        var advisor = new FakeAdvisor(new AdvisorScore("windscreen", 0.9m));

        Assert.Equal(ComponentSuggestionService.Outcome.NoDescription, (await Suggestions("customer-a", advisor).SuggestAsync(empty)).Item1);
        var described = await DraftDescribed("customer-a");
        Assert.Equal(ComponentSuggestionService.Outcome.NotFound, (await Suggestions("customer-b", advisor).SuggestAsync(described)).Item1);
        Assert.Equal(0, advisor.Calls);
    }

    [Fact]
    public async Task Nothing_is_added_until_the_customer_chooses_then_kept_suggestions_are_recorded()
    {
        var id = await DraftDescribed("customer-a");
        var advisor = new FakeAdvisor(new AdvisorScore("windscreen", 0.9m), new AdvisorScore("own_vehicle_damage", 0.7m), new AdvisorScore("flood", 0.3m));
        await Suggestions("customer-a", advisor).SuggestAsync(id);

        Assert.Empty((await ServiceFor("customer-a").GetDraftAsync(id))!.Components);

        await ServiceFor("customer-a").SetComponentsAsync(id, ["windscreen", "flood", "theft"]);

        using var db = NewContext();
        var saved = db.ComponentSuggestions.Single(s => s.ClaimId == id);
        Assert.Equal(["windscreen"], saved.Accepted);
        Assert.Equal(3, saved.Scores.Count);
        Assert.Equal("fake", saved.Model);
        Assert.Equal(0.6m, saved.Threshold);
    }
}
