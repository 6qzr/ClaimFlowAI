using System.Security.Cryptography;
using System.Text;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// What happened when the customer asked for a code.
public enum StartOutcome { CodeSent, Failed, LockedOut }

// Sign-in: details -> 6-digit code -> session (BR-ID-01, BR-ID-02, BR-ID-03).
//   Option A: mobile + licence  -> the session sees all of that customer's policies.
//   Option B: policy number     -> the session sees only that one policy.
// The rules live here; the queries live in the repositories.
// TimeProvider gives "now", so tests can move the clock forward instead of waiting.
public class VerificationService(IIdentityRepository identity, IPolicyRepository policies, IOtpSender sms, TimeProvider clock)
{
    // Business rules BR-ID-03 and BR-ID-04
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    public const int MaxAttempts = 3;
    public const int MaxCodesInWindow = 3;
    public static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);

    // Who the code is for: a customer (Option A) or a policy (Option B), and the mobile to text.
    private record Target(string Method, Guid? CustomerId, Guid? PolicyId, string Mobile);

    // Step 1: check the details, then send a code.
    public async Task<(StartOutcome Outcome, StartVerificationResponse? Challenge)> StartAsync(StartVerificationRequest request)
    {
        var target = request.Method?.Trim().ToUpperInvariant() switch
        {
            "A" => await FindByMobileAndLicenceAsync(request.Mobile, request.LicenceNumber),
            "B" => await FindByPolicyNumberAsync(request.PolicyNumber),
            _ => null,
        };

        // Wrong details (or a missing method) get the same generic message.
        if (target == null)
        {
            return (StartOutcome.Failed, null);
        }

        var now = clock.GetUtcNow();
        var mobile = target.Mobile;
        if (await IsLockedOutAsync(mobile, now))
        {
            return (StartOutcome.LockedOut, null);
        }

        // A random 6-digit code, e.g. "048213". Only its hash is saved.
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new OtpChallenge
        {
            Id = Guid.NewGuid(),
            Method = target.Method,
            CustomerId = target.CustomerId,
            PolicyId = target.PolicyId,
            Mobile = mobile,
            CodeHash = "",
            Status = "pending",
            CreatedAt = now,
            ExpiresAt = now + CodeLifetime,
        };
        challenge.CodeHash = Hash(challenge.Id, code);

        identity.AddChallenge(challenge);
        await identity.SaveChangesAsync();
        sms.Send(mobile, code);

        return (StartOutcome.CodeSent, new StartVerificationResponse(challenge.Id, Mask(mobile), challenge.ExpiresAt));
    }

    // Step 2: check the code. Returns null for every kind of failure (generic message).
    public async Task<ConfirmVerificationResponse?> ConfirmAsync(ConfirmVerificationRequest request)
    {
        var now = clock.GetUtcNow();
        var challenge = await identity.FindChallengeAsync(request.ChallengeId);
        if (challenge == null || challenge.Status != "pending")
        {
            return null;
        }

        // Too late: the code lived for 5 minutes.
        if (now > challenge.ExpiresAt)
        {
            challenge.Status = "expired";
            await identity.SaveChangesAsync();
            return null;
        }

        // Wrong code: count the attempt. The 3rd wrong attempt kills the code.
        if (!CodeMatches(challenge, request.Code ?? ""))
        {
            await identity.CountWrongAttemptAsync(challenge.Id, MaxAttempts);
            return null;
        }

        // Right code: mark it used. Only one request can do this, so one code gives one session.
        if (!await identity.MarkChallengeVerifiedAsync(challenge.Id, MaxAttempts))
        {
            return null;
        }

        var session = await CreateSessionAsync(challenge, now);
        // The session id is the token: a random value nobody can guess.
        return new ConfirmVerificationResponse(session.Id.ToString(), session.Role, session.ExpiresAt);
    }

    // Option A (BR-ID-01): the mobile and the licence must belong to the same customer.
    private async Task<Target?> FindByMobileAndLicenceAsync(string? mobile, string? licence)
    {
        var customer = await identity.FindCustomerAsync(mobile?.Trim() ?? "", licence?.Trim() ?? "");
        return customer == null ? null : new Target("A", customer.Id, null, customer.Mobile);
    }

    // Option B (BR-ID-02): the code goes to the policyholder's mobile,
    // which is the company's mobile when a company holds the policy.
    private async Task<Target?> FindByPolicyNumberAsync(string? policyNumber)
    {
        var policy = await policies.FindByNumberAsync(policyNumber?.Trim() ?? "");
        if (policy == null)
        {
            return null;
        }

        var mobile = await identity.FindPolicyholderMobileAsync(policy);
        return new Target("B", null, policy.Id, mobile);
    }

    // BR-ID-03: 3 codes within 15 minutes -> no new code until 15 minutes after the last one.
    private async Task<bool> IsLockedOutAsync(string mobile, DateTimeOffset now)
    {
        // Sorted here, not in SQL: SQLite (used in the tests) cannot sort by DateTimeOffset,
        // and one mobile only has a few codes.
        var codes = await identity.ListChallengesForMobileAsync(mobile);
        var lastThree = codes.OrderByDescending(c => c.CreatedAt).Take(MaxCodesInWindow).ToList();
        if (lastThree.Count < MaxCodesInWindow)
        {
            return false;
        }

        var newest = lastThree[0].CreatedAt;
        var oldest = lastThree[^1].CreatedAt;
        var tooManyTooFast = newest - oldest <= LockoutWindow;
        var stillLocked = now < newest + LockoutWindow;
        return tooManyTooFast && stillLocked;
    }

    // Creates the session. Option A sees the customer; Option B sees only the policy.
    private async Task<VerifiedSession> CreateSessionAsync(OtpChallenge challenge, DateTimeOffset now)
    {
        var flags = await FindFlagsAsync(challenge, now);

        var session = new VerifiedSession
        {
            Id = Guid.NewGuid(),
            Role = challenge.Method == "A" ? "customer-full" : "customer-policy-only",
            CustomerId = challenge.CustomerId,
            PolicyId = challenge.PolicyId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now + SessionTimeout,
            VerificationStatus = flags.Count == 0 ? "verified" : "flagged",
            Flags = flags.Count == 0 ? null : string.Join(", ", flags),
        };

        identity.AddSession(session);
        await identity.SaveChangesAsync();
        return session;
    }

    // BR-ID-05: an expired licence or registration is flagged, and the customer continues.
    // The registry mocks (#117) add the discrepancy and "registry down" cases later.
    private async Task<List<string>> FindFlagsAsync(OtpChallenge challenge, DateTimeOffset now)
    {
        // "Today" in Oman, not in UTC (like BR-INC-02). Oman is UTC+4 all year, with no daylight saving.
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(4)).DateTime);
        var flags = new List<string>();

        if (challenge.CustomerId is Guid customerId)
        {
            // Option A: the customer's licence, and the vehicles they own.
            if (await identity.HasExpiredLicenceAsync(customerId, today))
            {
                flags.Add("expired licence");
            }
            if (await identity.CustomerHasExpiredRegistrationAsync(customerId, today))
            {
                flags.Add("expired registration");
            }
        }
        else if (await identity.PolicyHasExpiredRegistrationAsync(challenge.PolicyId!.Value, today))
        {
            // Option B: no person is identified, so only the policy's vehicles are checked.
            flags.Add("expired registration");
        }

        return flags;
    }

    // The challenge id is mixed in, so the same code gives a different hash on every challenge.
    private static string Hash(Guid challengeId, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{challengeId}:{code}")));

    // FixedTimeEquals takes the same time for any input, so timing can't reveal the code.
    private static bool CodeMatches(OtpChallenge challenge, string code) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Hash(challenge.Id, code.Trim())),
            Encoding.UTF8.GetBytes(challenge.CodeHash));

    // "+96891000001" -> "****0001"
    private static string Mask(string mobile) => "****" + mobile[^4..];
}