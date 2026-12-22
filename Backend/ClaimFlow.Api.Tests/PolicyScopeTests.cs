using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Scoped access (#107): a session only sees what its sign-in allows,
// and it expires after 30 minutes without activity. Uses the seed data.
public class PolicyScopeTests : IDisposable
{
    private static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Fatma = Guid.Parse("10000000-0000-0000-0000-000000000003");
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001"); // Ahmed's
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004"); // the company's

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly TestClock clock = new();

    public PolicyScopeTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    // Saves a session the way sign-in would, and returns it.
    private async Task<VerifiedSession> SaveSessionAsync(string role, Guid? customerId, Guid? policyId)
    {
        var now = clock.GetUtcNow();
        var session = new VerifiedSession
        {
            Id = Guid.NewGuid(),
            Role = role,
            CustomerId = customerId,
            PolicyId = policyId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddMinutes(30),
            VerificationStatus = "verified",
        };
        using var db = NewContext();
        db.VerifiedSessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    private PolicyService NewPolicyService() => new(new PolicyRepository(NewContext()));

    // A CurrentSession that reads the given "Authorization" header.
    private CurrentSession ReaderWith(string header)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Authorization = header;
        return new CurrentSession(new IdentityRepository(NewContext()), new HttpContextAccessor { HttpContext = http }, clock);
    }

    [Fact]
    public async Task Option_a_sees_only_the_customers_own_policies()
    {
        var session = await SaveSessionAsync("customer-full", Ahmed, null);

        var list = await NewPolicyService().ListAsync(session);

        Assert.Equal(["AMN-POL-0001", "AMN-POL-0005"], list.Select(p => p.PolicyNumber));
        // AMN-POL-0001 shows its latest version: comprehensive
        Assert.Equal("comprehensive", list[0].ProductCode);
    }

    [Fact]
    public async Task Authorised_driver_does_not_see_the_company_policy_with_option_a()
    {
        // BR-ID-07: AMN-POL-0004 names Fatma as a driver, but it is the company's data.
        // To report for the company car, she signs in with the policy number (Option B).
        var session = await SaveSessionAsync("customer-full", Fatma, null);

        var list = await NewPolicyService().ListAsync(session);

        Assert.Empty(list);
    }

    [Fact]
    public async Task Company_policy_lists_its_authorised_drivers_and_no_company()
    {
        var session = await SaveSessionAsync("customer-policy-only", null, Policy4);

        var drivers = await NewPolicyService().ListDriversAsync(session, Policy4, null);

        Assert.Equal(["Fatma Al Rawahi", "Khalid Al Amri"], drivers!.Select(d => d.FullName));
        Assert.All(drivers!, d => Assert.Equal("authorised driver", d.Role));
    }

    [Fact]
    public async Task Personal_policy_lists_the_policyholder_as_a_driver()
    {
        var session = await SaveSessionAsync("customer-full", Ahmed, null);

        var drivers = await NewPolicyService().ListDriversAsync(session, Policy1, null);

        var ahmed = Assert.Single(drivers!);
        Assert.Equal("policyholder", ahmed.Role);
    }

    [Fact]
    public async Task Drivers_of_someone_elses_policy_are_not_found()
    {
        var session = await SaveSessionAsync("customer-full", Ahmed, null);

        Assert.Null(await NewPolicyService().ListDriversAsync(session, Policy4, null));
    }

    [Fact]
    public async Task Option_b_sees_only_one_policy()
    {
        var session = await SaveSessionAsync("customer-policy-only", null, Policy4);

        var list = await NewPolicyService().ListAsync(session);

        Assert.Equal(["AMN-POL-0004"], list.Select(p => p.PolicyNumber));
    }

    [Fact]
    public async Task Someone_elses_policy_is_not_found()
    {
        var session = await SaveSessionAsync("customer-policy-only", null, Policy4);

        var policy = await NewPolicyService().GetAsync(session, Policy1);

        Assert.Null(policy);
    }

    [Fact]
    public async Task Valid_token_finds_the_session_and_resets_the_30_minutes()
    {
        var saved = await SaveSessionAsync("customer-full", Ahmed, null);
        clock.Advance(TimeSpan.FromMinutes(20));

        var session = await ReaderWith($"Bearer {saved.Id}").GetAsync();

        Assert.NotNull(session);
        Assert.Equal(clock.GetUtcNow().AddMinutes(30), session.ExpiresAt);
    }

    [Fact]
    public async Task Session_expires_after_30_minutes_without_activity()
    {
        var saved = await SaveSessionAsync("customer-full", Ahmed, null);
        clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Null(await ReaderWith($"Bearer {saved.Id}").GetAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bearer not-a-token")]
    [InlineData("Bearer 00000000-0000-0000-0000-000000000099")]
    public async Task Missing_or_wrong_token_has_no_session(string header)
    {
        Assert.Null(await ReaderWith(header).GetAsync());
    }

    private class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 20, 6, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan time) => now += time;
    }
}