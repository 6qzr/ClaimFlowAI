using System.Security.Cryptography;
using System.Text;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

// What happened when the customer asked for a code.
public enum StartOutcome { CodeSent, Failed, LockedOut }

// Option A sign-in: mobile + licence -> 6-digit code -> session (BR-ID-01, BR-ID-03).
// TimeProvider gives "now", so tests can move the clock forward instead of waiting.
public class VerificationService(ClaimFlowContext db, IOtpSender sms, TimeProvider clock)
{
    // Business rules BR-ID-03 and BR-ID-04
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    public const int MaxAttempts = 3;
    public const int MaxCodesInWindow = 3;
    public static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);

    // Step 1: check mobile + licence, then send a code.
    public async Task<(StartOutcome Outcome, StartVerificationResponse? Challenge)> StartAsync(StartVerificationRequest request)
    {
        var mobile = request.Mobile?.Trim() ?? "";
        var licence = request.LicenceNumber?.Trim() ?? "";
        var now = clock.GetUtcNow();

        // Both must belong to the same customer. If not, the caller gets the generic message.
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Mobile == mobile && c.LicenceNumber == licence);
        if (customer == null)
        {
            return (StartOutcome.Failed, null);
        }

        if (await IsLockedOutAsync(mobile, now))
        {
            return (StartOutcome.LockedOut, null);
        }

        // A random 6-digit code, e.g. "048213". Only its hash is saved.
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new OtpChallenge
        {
            Id = Guid.NewGuid(),
            Method = "A",
            CustomerId = customer.Id,
            Mobile = mobile,
            CodeHash = "",
            Status = "pending",
            CreatedAt = now,
            ExpiresAt = now + CodeLifetime,
        };
        challenge.CodeHash = Hash(challenge.Id, code);

        db.OtpChallenges.Add(challenge);
        await db.SaveChangesAsync();
        sms.Send(mobile, code);

        return (StartOutcome.CodeSent, new StartVerificationResponse(challenge.Id, Mask(mobile), challenge.ExpiresAt));
    }

    // Step 2: check the code. Returns null for every kind of failure (generic message).
    public async Task<ConfirmVerificationResponse?> ConfirmAsync(ConfirmVerificationRequest request)
    {
        var now = clock.GetUtcNow();
        var challenge = await db.OtpChallenges.FindAsync(request.ChallengeId);
        if (challenge == null || challenge.Status != "pending")
        {
            return null;
        }

        // Too late: the code lived for 5 minutes.
        if (now > challenge.ExpiresAt)
        {
            challenge.Status = "expired";
            await db.SaveChangesAsync();
            return null;
        }

        // Wrong code: count the attempt. The 3rd wrong attempt kills the code.
        if (!CodeMatches(challenge, request.Code ?? ""))
        {
            await CountWrongAttemptAsync(challenge.Id);
            return null;
        }

        // Right code: mark it used in one update that only works while it is still pending.
        // If two requests arrive at the same moment, only one of them gets a session.
        var used = await db.OtpChallenges
            .Where(c => c.Id == challenge.Id && c.Status == "pending" && c.Attempts < MaxAttempts)            
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, "verified"));
        if (used == 0)
        {
            return null;
        }

        var session = await CreateSessionAsync(challenge.CustomerId!.Value, now);
        return new ConfirmVerificationResponse(session.Id, session.Role, session.ExpiresAt);
    }

    // Adds 1 to the attempts inside the database, not in C#. Two wrong guesses at the same
    // moment then can't both read "2 attempts" and slip a 4th guess through.
    private async Task CountWrongAttemptAsync(Guid challengeId)
    {
        await db.OtpChallenges
            .Where(c => c.Id == challengeId && c.Status == "pending" && c.Attempts < MaxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Attempts, c => c.Attempts + 1));

        // The 3rd wrong attempt cancels the code.
        await db.OtpChallenges
            .Where(c => c.Id == challengeId && c.Status == "pending" && c.Attempts >= MaxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, "cancelled"));
    }

    // BR-ID-03: 3 codes within 15 minutes -> no new code until 15 minutes after the last one.
    private async Task<bool> IsLockedOutAsync(string mobile, DateTimeOffset now)
    {
        // Load this mobile's codes and sort them here, not in SQL: SQLite (used in the tests)
        // cannot sort by DateTimeOffset, and one mobile only has a few codes.
        var codes = await db.OtpChallenges.Where(c => c.Mobile == mobile).ToListAsync();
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

    // BR-ID-05: an expired licence or registration is flagged, and the customer continues.
    // The registry mocks (#117) add the discrepancy and "registry down" cases later.
    private async Task<VerifiedSession> CreateSessionAsync(Guid customerId, DateTimeOffset now)
    {
        // "Today" in Oman, not in UTC (like BR-INC-02). Oman is UTC+4 all year, with no daylight saving.
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(4)).DateTime);
        var flags = new List<string>();

        var customer = await db.Customers.FindAsync(customerId);
        if (customer!.LicenceExpiry < today)
        {
            flags.Add("expired licence");
        }

        var ownedVehicles = from owner in db.VehicleOwners
                            join vehicle in db.Vehicles on owner.VehicleId equals vehicle.Id
                            where owner.CustomerId == customerId
                            select vehicle;
        if (await ownedVehicles.AnyAsync(v => v.RegistrationExpiry < today))
        {
            flags.Add("expired registration");
        }

        var session = new VerifiedSession
        {
            Id = Guid.NewGuid(),
            Role = "customer-full",
            CustomerId = customerId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now + SessionTimeout,
            VerificationStatus = flags.Count == 0 ? "verified" : "flagged",
            Flags = flags.Count == 0 ? null : string.Join(", ", flags),
        };

        db.VerifiedSessions.Add(session);
        await db.SaveChangesAsync();
        return session;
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
