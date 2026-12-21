using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

// Data access for sign-in: customers, companies, OTP codes and sessions.
// The services decide WHAT to do; this class knows HOW it is stored.
public interface IIdentityRepository
{
    // Option A: the customer whose mobile AND licence match, or null.
    Task<Customer?> FindCustomerAsync(string mobile, string licenceNumber);

    // The mobile that receives the code for a policy: the holder's (person or company).
    Task<string> FindPolicyholderMobileAsync(Policy policy);

    // True when the customer's licence ended before "today".
    Task<bool> HasExpiredLicenceAsync(Guid customerId, DateOnly today);

    // True when a vehicle the customer owns, or a vehicle on the policy, has an expired registration.
    Task<bool> CustomerHasExpiredRegistrationAsync(Guid customerId, DateOnly today);
    Task<bool> PolicyHasExpiredRegistrationAsync(Guid policyId, DateOnly today);

    void AddChallenge(OtpChallenge challenge);
    Task<OtpChallenge?> FindChallengeAsync(Guid id);

    // Every code sent to this mobile (one mobile only has a few).
    Task<List<OtpChallenge>> ListChallengesForMobileAsync(string mobile);

    // Marks the code used, only while it is pending with attempts left. False if it wasn't.
    Task<bool> MarkChallengeVerifiedAsync(Guid id, int maxAttempts);

    // Adds 1 wrong attempt in the database, and cancels the code at maxAttempts.
    Task CountWrongAttemptAsync(Guid id, int maxAttempts);

    void AddSession(VerifiedSession session);
    Task<VerifiedSession?> FindSessionAsync(Guid id);

    Task SaveChangesAsync();
}

public class IdentityRepository(ClaimFlowContext db) : IIdentityRepository
{
    public Task<Customer?> FindCustomerAsync(string mobile, string licenceNumber) =>
        db.Customers.FirstOrDefaultAsync(c => c.Mobile == mobile && c.LicenceNumber == licenceNumber);

    public async Task<string> FindPolicyholderMobileAsync(Policy policy) =>
        policy.PolicyholderCustomerId != null
            ? (await db.Customers.FindAsync(policy.PolicyholderCustomerId))!.Mobile
            : (await db.Companies.FindAsync(policy.PolicyholderCompanyId))!.Mobile;

    public Task<bool> HasExpiredLicenceAsync(Guid customerId, DateOnly today) =>
        db.Customers.AnyAsync(c => c.Id == customerId && c.LicenceExpiry < today);

    public Task<bool> CustomerHasExpiredRegistrationAsync(Guid customerId, DateOnly today) =>
        (from owner in db.VehicleOwners
         join vehicle in db.Vehicles on owner.VehicleId equals vehicle.Id
         where owner.CustomerId == customerId && vehicle.RegistrationExpiry < today
         select vehicle).AnyAsync();

    public Task<bool> PolicyHasExpiredRegistrationAsync(Guid policyId, DateOnly today) =>
        (from version in db.PolicyVersions
         join vehicle in db.Vehicles on version.VehicleId equals vehicle.Id
         where version.PolicyId == policyId && vehicle.RegistrationExpiry < today
         select vehicle).AnyAsync();

    public void AddChallenge(OtpChallenge challenge) => db.OtpChallenges.Add(challenge);

    public async Task<OtpChallenge?> FindChallengeAsync(Guid id) => await db.OtpChallenges.FindAsync(id);

    public Task<List<OtpChallenge>> ListChallengesForMobileAsync(string mobile) =>
        db.OtpChallenges.Where(c => c.Mobile == mobile).ToListAsync();

    // One conditional update: if two requests arrive at the same moment, only one changes the row.
    public async Task<bool> MarkChallengeVerifiedAsync(Guid id, int maxAttempts)
    {
        var changed = await db.OtpChallenges
            .Where(c => c.Id == id && c.Status == "pending" && c.Attempts < maxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, "verified"));
        return changed == 1;
    }

    // Counted inside the database, not in C#, so two wrong guesses at the same moment
    // can't both read "2 attempts" and slip a 4th guess through.
    public async Task CountWrongAttemptAsync(Guid id, int maxAttempts)
    {
        await db.OtpChallenges
            .Where(c => c.Id == id && c.Status == "pending" && c.Attempts < maxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Attempts, c => c.Attempts + 1));

        await db.OtpChallenges
            .Where(c => c.Id == id && c.Status == "pending" && c.Attempts >= maxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, "cancelled"));
    }

    public void AddSession(VerifiedSession session) => db.VerifiedSessions.Add(session);

    public async Task<VerifiedSession?> FindSessionAsync(Guid id) => await db.VerifiedSessions.FindAsync(id);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}