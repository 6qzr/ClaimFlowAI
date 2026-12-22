using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// Reads policies, but only the ones the session is allowed to see (BR-ID-01, BR-ID-02).
public class PolicyService(IPolicyRepository policies)
{
    public async Task<List<PolicySummaryResponse>> ListAsync(VerifiedSession session)
    {
        var result = new List<PolicySummaryResponse>();
        foreach (var policy in await VisiblePoliciesAsync(session))
        {
            var latest = await policies.FindLatestVersionAsync(policy.Id);
            result.Add(new PolicySummaryResponse(policy.Id, policy.PolicyNumber, latest.ProductCode, latest.Status));
        }
        return result;
    }

    // Returns null when the policy doesn't exist OR is outside the session's scope,
    // so the caller answers 404 in both cases and reveals nothing.
    public async Task<PolicyDetailResponse?> GetAsync(VerifiedSession session, Guid policyId)
    {
        var policy = (await VisiblePoliciesAsync(session)).FirstOrDefault(p => p.Id == policyId);
        if (policy == null)
        {
            return null;
        }

        var v = await policies.FindLatestVersionAsync(policy.Id);
        return new PolicyDetailResponse(policy.Id, policy.PolicyNumber, v.VersionNumber, v.ProductCode,
            v.Status, v.StartDate, v.EndDate, v.VehicleId, v.InsuredValue);
    }

    // The policy history: every version, oldest first. Null when outside the session's scope.
    public async Task<List<PolicyVersionResponse>?> ListVersionsAsync(VerifiedSession session, Guid policyId)
    {
        if (!await CanSeeAsync(session, policyId))
        {
            return null;
        }

        var versions = await policies.ListVersionsAsync(policyId);
        return versions.Select(v => ToResponse(v, null)).ToList();
    }

    // BR-POL-02: the version in force on a date (the incident date), not today's version.
    // BR-POL-03: no version covers the date -> a flag, and the claim continues for human review.
    // Null when the policy is outside the session's scope.
    public async Task<PolicyVersionResponse?> GetVersionOnDateAsync(VerifiedSession session, Guid policyId, DateOnly date)
    {
        if (!await CanSeeAsync(session, policyId))
        {
            return null;
        }

        var versions = await policies.ListVersionsAsync(policyId);
        // Both dates count: a version from 1 Jul to 30 Sep covers 30 Sep.
        var version = versions.FirstOrDefault(v => v.StartDate <= date && date <= v.EndDate);

        return version == null
            ? new PolicyVersionResponse(policyId, null, null, null, null, null, null, null, null, "no active policy on incident date")
            : ToResponse(version, null);
    }

    // Who may be chosen as the driver in a claim (BR-COV-04: the driver must be the policyholder
    // or an authorised driver named on the policy). With a date, the version in force that day
    // is used; without one, the latest version. Null when outside the session's scope.
    public async Task<List<DriverResponse>?> ListDriversAsync(VerifiedSession session, Guid policyId, DateOnly? date)
    {
        var policy = (await VisiblePoliciesAsync(session)).FirstOrDefault(p => p.Id == policyId);
        if (policy == null)
        {
            return null;
        }

        var versions = await policies.ListVersionsAsync(policyId);
        var version = date == null
            ? versions.Last()
            : versions.FirstOrDefault(v => v.StartDate <= date && date <= v.EndDate);

        var drivers = new List<DriverResponse>();

        // A person who holds the policy may drive; a company can't drive, so it is skipped.
        var holder = await policies.FindPolicyholderPersonAsync(policy);
        if (holder != null)
        {
            drivers.Add(new DriverResponse(holder.Id, holder.FullName, "policyholder"));
        }

        // No version on that date (BR-POL-03): only the policyholder is listed.
        if (version != null)
        {
            foreach (var driver in await policies.ListDriversAsync(version.Id))
            {
                drivers.Add(new DriverResponse(driver.Id, driver.FullName, "authorised driver"));
            }
        }

        return drivers;
    }

    private async Task<bool> CanSeeAsync(VerifiedSession session, Guid policyId) =>
        (await VisiblePoliciesAsync(session)).Any(p => p.Id == policyId);

    private static PolicyVersionResponse ToResponse(PolicyVersion v, string? flag) =>
        new(v.PolicyId, v.Id, v.VersionNumber, v.ProductCode, v.Status, v.StartDate, v.EndDate, v.VehicleId, v.InsuredValue, flag);

    // The scope rule in one place:
    //   Option A (customer-full): the policies this customer holds, and the policies
    //     that name them as an authorised driver (BR-ID-06), e.g. Fatma and the company Hilux.
    //   Option B (customer-policy-only): only the one policy they signed in with.
    private async Task<List<Policy>> VisiblePoliciesAsync(VerifiedSession session)
    {
        if (session.Role == "customer-full")
        {
            var held = await policies.ListHeldByCustomerAsync(session.CustomerId!.Value);
            var driven = await policies.ListDrivenByCustomerAsync(session.CustomerId!.Value);
            return held.Concat(driven).DistinctBy(p => p.Id).OrderBy(p => p.PolicyNumber).ToList();
        }

        var policy = await policies.FindAsync(session.PolicyId!.Value);
        return policy == null ? [] : [policy];
    }
}