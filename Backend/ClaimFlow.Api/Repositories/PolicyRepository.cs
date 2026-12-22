using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

// Data access for policies and their versions.
public interface IPolicyRepository
{
    Task<Policy?> FindByNumberAsync(string policyNumber);

    // The policies this customer holds, sorted by number.
    Task<List<Policy>> ListHeldByCustomerAsync(Guid customerId);

    Task<Policy?> FindAsync(Guid id);

    // The version with the highest number is the latest one.
    Task<PolicyVersion> FindLatestVersionAsync(Guid policyId);

    // Every version of the policy, oldest first (the policy history).
    Task<List<PolicyVersion>> ListVersionsAsync(Guid policyId);

    // The authorised drivers named on one version.
    Task<List<Customer>> ListDriversAsync(Guid policyVersionId);

    // The policyholder when it is a person; null when a company holds the policy.
    Task<Customer?> FindPolicyholderPersonAsync(Policy policy);

    Task<Vehicle> FindVehicleAsync(Guid vehicleId);
}

public class PolicyRepository(ClaimFlowContext db) : IPolicyRepository
{
    public Task<Policy?> FindByNumberAsync(string policyNumber) =>
        db.Policies.FirstOrDefaultAsync(p => p.PolicyNumber == policyNumber);

    public Task<List<Policy>> ListHeldByCustomerAsync(Guid customerId) =>
        db.Policies
            .Where(p => p.PolicyholderCustomerId == customerId)
            .OrderBy(p => p.PolicyNumber)
            .ToListAsync();

    public async Task<Policy?> FindAsync(Guid id) => await db.Policies.FindAsync(id);

    public Task<PolicyVersion> FindLatestVersionAsync(Guid policyId) =>
        db.PolicyVersions
            .Where(v => v.PolicyId == policyId)
            .OrderByDescending(v => v.VersionNumber)
            .FirstAsync();

    public Task<List<Customer>> ListDriversAsync(Guid policyVersionId) =>
        (from driver in db.PolicyVersionDrivers
         join customer in db.Customers on driver.CustomerId equals customer.Id
         where driver.PolicyVersionId == policyVersionId
         orderby customer.FullName
         select customer).ToListAsync();

    public async Task<Customer?> FindPolicyholderPersonAsync(Policy policy) =>
        policy.PolicyholderCustomerId == null ? null : await db.Customers.FindAsync(policy.PolicyholderCustomerId);

    public async Task<Vehicle> FindVehicleAsync(Guid vehicleId) => (await db.Vehicles.FindAsync(vehicleId))!;

    public Task<List<PolicyVersion>> ListVersionsAsync(Guid policyId) =>
        db.PolicyVersions
            .Where(v => v.PolicyId == policyId)
            .OrderBy(v => v.VersionNumber)
            .ToListAsync();
}