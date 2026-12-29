using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimFlow.Api.Tests;

// The policy assistant's .NET side (docs/design/t2-policy-assistant.md): scope, the policy facts
// sent to the AI, what is saved. The AI service is faked; CI never calls a model.
public class PolicyAssistantServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public PolicyAssistantServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new SqliteContext(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private class SqliteContext(DbContextOptions<ClaimFlowContext> options) : ClaimFlowContext(options)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    // Seeded (Data/IdentitySeed.cs): AMN-POL-0001 Comprehensive from 1 Oct 2026, AMN-POL-0005 lapsed in 2025.
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004");
    private static readonly Guid Policy5 = Guid.Parse("40000000-0000-0000-0000-000000000005");

    private class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private record Customer(string Id, List<Guid> Policies) : ICurrentCustomer, ICustomerVehicles
    {
        public Guid? PolicyId => null;
        public Task<bool> CanSeePolicyAsync(Guid policyId) => Task.FromResult(Policies.Contains(policyId));
        public Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate) => Task.FromResult<string?>(null);
        public Task<List<Guid>> ListVehicleIdsAsync() => Task.FromResult(new List<Guid>());
        public Task<List<Guid>> ListPolicyIdsAsync() => Task.FromResult(Policies);
    }

    private class FakeAdvisor(PolicyAdvice? advice) : IPolicyAdvisor
    {
        public List<(string Question, PolicyFacts Policy)> Asked { get; } = [];

        public Task<PolicyAdvice?> AskAsync(string question, PolicyFacts policy)
        {
            Asked.Add((question, policy));
            return Task.FromResult(advice);
        }
    }

    private static readonly PolicyAdvice Windscreen = new("answered", "Yes, up to OMR 150.",
        [new AdvisorCitation("chunk-1", "COMP-4", "Comprehensive policy wording: Windscreen", "Windscreen is covered up to a limit of OMR 150.")], "claimflow");

    private (PolicyAssistantService, FakeAdvisor) Service(List<Guid> policies, PolicyAdvice? advice = null, string id = "customer:ahmed")
    {
        var advisor = new FakeAdvisor(advice ?? Windscreen);
        var customer = new Customer(id, policies);
        var clock = new Clock(new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero));
        return (new PolicyAssistantService(NewContext(), customer, customer, advisor, clock), advisor);
    }

    [Fact]
    public async Task Answers_about_the_only_policy_and_sends_its_facts_not_the_customer()
    {
        var (service, advisor) = Service([Policy1]);

        var (outcome, answer) = await service.AskAsync("  Is my windscreen covered?  ", null);

        Assert.Equal(PolicyAssistantService.Outcome.Ok, outcome);
        Assert.Equal("answered", answer!.Status);
        Assert.Equal("AMN-POL-0001", answer.PolicyNumber);
        Assert.Equal("COMP-4", Assert.Single(answer.Citations).Clause);
        var (question, facts) = Assert.Single(advisor.Asked);
        Assert.Equal("Is my windscreen covered?", question);
        Assert.Equal(new PolicyFacts("comprehensive", true, new DateOnly(2026, 10, 1), new DateOnly(2027, 6, 30), 9500m), facts);
    }

    [Fact]
    public async Task A_policy_the_session_cannot_see_is_not_found_and_the_ai_is_not_asked()
    {
        var (service, advisor) = Service([Policy1]);

        var (outcome, _) = await service.AskAsync("Is my windscreen covered?", Policy4);

        Assert.Equal(PolicyAssistantService.Outcome.NotFound, outcome);
        Assert.Empty(advisor.Asked);
    }

    [Fact]
    public async Task Several_policies_need_a_choice()
    {
        var (service, _) = Service([Policy1, Policy5]);

        Assert.Equal(PolicyAssistantService.Outcome.ChoosePolicy, (await service.AskAsync("Is fire covered?", null)).Item1);
        Assert.Equal(PolicyAssistantService.Outcome.Ok, (await service.AskAsync("Is fire covered?", Policy5)).Item1);
    }

    [Fact]
    public async Task A_lapsed_policy_is_sent_as_not_in_force()
    {
        var (service, advisor) = Service([Policy5]);

        await service.AskAsync("Is fire covered?", null);

        Assert.False(advisor.Asked[0].Policy.InForceToday);
        Assert.Equal("basic", advisor.Asked[0].Policy.ProductCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task An_empty_question_is_refused(string? question)
    {
        var (service, _) = Service([Policy1]);

        Assert.Equal(PolicyAssistantService.Outcome.BadQuestion, (await service.AskAsync(question, null)).Item1);
        Assert.Equal(PolicyAssistantService.Outcome.BadQuestion, (await service.AskAsync(new string('a', 501), null)).Item1);
    }

    [Fact]
    public async Task AI_unavailable_is_a_normal_answer_and_every_question_is_saved()
    {
        var advisor = new FakeAdvisor(null);
        var customer = new Customer("policy:x", [Policy1]);
        var service = new PolicyAssistantService(NewContext(), customer, customer, advisor, new Clock(DateTimeOffset.Parse("2026-12-28T08:00:00Z")));

        var (_, answer) = await service.AskAsync("Is my windscreen covered?", null);
        await Service([Policy1]).Item1.AskAsync("Is theft covered?", null);

        Assert.Equal("unavailable", answer!.Status);
        Assert.Equal(PolicyAssistantService.Unavailable, answer.Answer);
        using var db = NewContext();
        var saved = db.PolicyQuestions.OrderBy(q => q.Question).ToList();
        Assert.Equal(["Is my windscreen covered?", "Is theft covered?"], saved.Select(q => q.Question));
        Assert.Equal("policy:x", saved[0].Subject);
        Assert.Empty(saved[0].CitedChunkIds);
        Assert.Equal(["chunk-1"], saved[1].CitedChunkIds);
        Assert.Equal("claimflow", saved[1].Model);
    }
}
