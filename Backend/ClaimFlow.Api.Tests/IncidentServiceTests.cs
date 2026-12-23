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

    private IncidentService ServiceFor(string customerId, Guid? policyId = null) =>
        new(new IncidentRepository(NewContext()), new FixedCustomer(customerId, policyId));

    // A signed-in customer without a database session. Option A by default (no PolicyId).
    // Any incident date before 2026 has no policy in force, so the flag is easy to predict.
    // MayChoose: a policy an Option A customer may put on the draft later.
    private record FixedCustomer(string Id, Guid? PolicyId = null, Guid? MayChoose = null) : ICurrentCustomer
    {
        public Task<bool> CanSeePolicyAsync(Guid policyId) => Task.FromResult(policyId == (MayChoose ?? PolicyId));

        public Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate) =>
            Task.FromResult(incidentDate.Year < 2026 ? SessionCustomer.NoActivePolicy : null);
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
        var service = new IncidentService(new IncidentRepository(NewContext()), new FixedCustomer("customer:ahmed", MayChoose: Policy1));
        var draft = await service.CreateDraftAsync();
        var dated = await service.SetFactAsync(draft.Id, "incident_date", "2025-06-01");
        Assert.Null(dated!.PolicyFlag); // no policy yet, nothing to check

        var chosen = await service.SetPolicyAsync(draft.Id, Policy1);

        Assert.Equal(SessionCustomer.NoActivePolicy, chosen!.PolicyFlag);
    }
}
