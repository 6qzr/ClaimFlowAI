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

    // The scope rule in one place:
    //   Option A (customer-full): the policies this customer holds.
    //   Option B (customer-policy-only): only the one policy they signed in with.
    private async Task<List<Policy>> VisiblePoliciesAsync(VerifiedSession session)
    {
        if (session.Role == "customer-full")
        {
            return await policies.ListHeldByCustomerAsync(session.CustomerId!.Value);
        }

        var policy = await policies.FindAsync(session.PolicyId!.Value);
        return policy == null ? [] : [policy];
    }
}