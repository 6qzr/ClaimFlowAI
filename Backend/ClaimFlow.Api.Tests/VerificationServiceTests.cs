using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Option A sign-in (#102), tested on in-memory SQLite with the seed data from Data/IdentitySeed.cs.
// Ahmed: +96891000001 / LIC-1001. Salim: +96891000002 / LIC-1002 (expired licence and registration).
public class VerificationServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly TestClock clock = new();
    private readonly CapturingSms sms = new();

    public VerificationServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();   // creates the tables and inserts the seed data
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private VerificationService NewService()
    {
        var db = NewContext();
        var identity = new IdentityRepository(db);
        var checks = new IdentityChecks(identity, new MockRegistryClient());
        return new(identity, new PolicyRepository(db), checks, sms, clock);
    }
    private static StartVerificationRequest Ahmed => new("A", "+96891000001", "LIC-1001", null);

    // Starts a sign-in for Ahmed and returns the challenge id.
    private async Task<Guid> StartAhmedAsync()
    {
        var (_, challenge) = await NewService().StartAsync(Ahmed);
        return challenge!.ChallengeId;
    }

    [Fact]
    public async Task Matching_mobile_and_licence_sends_a_six_digit_code()
    {
        var (outcome, challenge) = await NewService().StartAsync(Ahmed);

        Assert.Equal(StartOutcome.CodeSent, outcome);
        Assert.Equal("****0001", challenge!.MaskedMobile);
        Assert.Matches("^[0-9]{6}$", sms.LastCode);
    }

    [Fact]
    public async Task Mobile_and_licence_of_different_customers_fail()
    {
        // Ahmed's mobile with Salim's licence
        var (outcome, challenge) = await NewService().StartAsync(new("A", "+96891000001", "LIC-1002", null));

        Assert.Equal(StartOutcome.Failed, outcome);
        Assert.Null(challenge);
        Assert.Null(sms.LastCode);
    }

    [Fact]
    public async Task Only_the_hash_of_the_code_is_saved()
    {
        var id = await StartAhmedAsync();

        var saved = await NewContext().OtpChallenges.FindAsync(id);
        Assert.NotEqual(sms.LastCode, saved!.CodeHash);
    }

    [Fact]
    public async Task Right_code_creates_a_full_session()
    {
        var id = await StartAhmedAsync();

        var session = await NewService().ConfirmAsync(new(id, sms.LastCode));

        Assert.NotNull(session);
        Assert.Equal("customer-full", session.Role);
        Assert.Equal(clock.GetUtcNow().AddMinutes(30), session.ExpiresAt);
    }

    [Fact]
    public async Task A_code_works_only_once()
    {
        var id = await StartAhmedAsync();
        await NewService().ConfirmAsync(new(id, sms.LastCode));

        var second = await NewService().ConfirmAsync(new(id, sms.LastCode));

        Assert.Null(second);
    }

    [Fact]
    public async Task Code_expires_after_five_minutes()
    {
        var id = await StartAhmedAsync();
        clock.Advance(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(1)));

        var session = await NewService().ConfirmAsync(new(id, sms.LastCode));

        Assert.Null(session);
        Assert.Equal("expired", (await NewContext().OtpChallenges.FindAsync(id))!.Status);
    }

    [Fact]
    public async Task Third_wrong_code_cancels_the_challenge()
    {
        var id = await StartAhmedAsync();
        var rightCode = sms.LastCode;

        for (var i = 0; i < 3; i++)
        {
            await NewService().ConfirmAsync(new(id, "000000"));
        }

        // Even the right code no longer works.
        Assert.Null(await NewService().ConfirmAsync(new(id, rightCode)));
        Assert.Equal("cancelled", (await NewContext().OtpChallenges.FindAsync(id))!.Status);
    }

    [Fact]
    public async Task Fourth_code_within_fifteen_minutes_is_locked_out()
    {
        for (var i = 0; i < 3; i++)
        {
            await NewService().StartAsync(Ahmed);
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        var (outcome, _) = await NewService().StartAsync(Ahmed);

        Assert.Equal(StartOutcome.LockedOut, outcome);
    }

    [Fact]
    public async Task Lockout_ends_fifteen_minutes_after_the_last_code()
    {
        for (var i = 0; i < 3; i++)
        {
            await NewService().StartAsync(Ahmed);
        }
        clock.Advance(TimeSpan.FromMinutes(15));

        var (outcome, _) = await NewService().StartAsync(Ahmed);

        Assert.Equal(StartOutcome.CodeSent, outcome);
    }

    [Fact]
    public async Task Expired_licence_and_registration_are_flagged_not_blocked()
    {
        var (_, challenge) = await NewService().StartAsync(new("A", "+96891000002", "LIC-1002", null));
        await NewService().ConfirmAsync(new(challenge!.ChallengeId, sms.LastCode));

        var session = await NewContext().VerifiedSessions.SingleAsync();
        Assert.Equal("flagged", session.VerificationStatus);
        Assert.Equal("expired licence, expired registration", session.Flags);
    }

    
    [Fact]
    public async Task Matching_registry_gives_a_verified_session()
    {
        var id = await StartAhmedAsync();
        await NewService().ConfirmAsync(new(id, sms.LastCode));

        var session = await NewContext().VerifiedSessions.SingleAsync();
        Assert.Equal("verified", session.VerificationStatus);
        Assert.Null(session.Flags);
    }

    [Fact]
    public async Task Registry_name_that_differs_is_flagged_as_a_discrepancy()
    {
        // The mock licence registry spells Maryam's name "Mariam".
        var (_, challenge) = await NewService().StartAsync(new("A", "+96891000005", "LIC-1005", null));
        await NewService().ConfirmAsync(new(challenge!.ChallengeId, sms.LastCode));

        var session = await NewContext().VerifiedSessions.SingleAsync();
        Assert.Equal("flagged", session.VerificationStatus);
        Assert.Equal("registry discrepancy", session.Flags);
    }

    [Fact]
    public async Task Registry_down_makes_the_session_pending_not_blocked()
    {
        // The mock licence registry is "down" for Khalid's licence.
        var (_, challenge) = await NewService().StartAsync(new("A", "+96891000004", "LIC-1004", null));
        var result = await NewService().ConfirmAsync(new(challenge!.ChallengeId, sms.LastCode));

        Assert.NotNull(result);
        var session = await NewContext().VerifiedSessions.SingleAsync();
        Assert.Equal("pending", session.VerificationStatus);
        Assert.Equal("registry unavailable", session.Flags);
    }

    [Fact]
    public async Task Option_b_sends_the_code_to_the_company_mobile_and_scopes_to_one_policy()
    {
        // AMN-POL-0004 is held by Oman Logistics LLC (+96824000001).
        var (outcome, challenge) = await NewService().StartAsync(new("B", null, null, "AMN-POL-0004"));
        Assert.Equal(StartOutcome.CodeSent, outcome);
        Assert.Equal("****0001", challenge!.MaskedMobile);

        var result = await NewService().ConfirmAsync(new(challenge.ChallengeId, sms.LastCode));

        Assert.Equal("customer-policy-only", result!.Role);
        var session = await NewContext().VerifiedSessions.SingleAsync();
        Assert.Null(session.CustomerId);
        Assert.Equal(Guid.Parse("40000000-0000-0000-0000-000000000004"), session.PolicyId);
    }

    [Fact]
    public async Task Option_b_with_an_unknown_policy_number_fails()
    {
        var (outcome, _) = await NewService().StartAsync(new("B", null, null, "AMN-POL-9999"));

        Assert.Equal(StartOutcome.Failed, outcome);
    }

    [Fact]
    public async Task Missing_method_fails()
    {
        var (outcome, _) = await NewService().StartAsync(new(null, "+96891000001", "LIC-1001", null));

        Assert.Equal(StartOutcome.Failed, outcome);
    }

    // A clock the test controls. It starts on 20 Dec 2026 at 10:00 Muscat time.
    private class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 20, 6, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan time) => now += time;
    }

    // Keeps the last code instead of sending an SMS.
    private class CapturingSms : IOtpSender
    {
        public string? LastCode { get; private set; }
        public void Send(string mobile, string code) => LastCode = code;
    }
}
