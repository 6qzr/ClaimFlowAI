using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Services;

// ICurrentCustomer backed by T1's signed-in session. [SignedIn] finds the session once per
// request and hands it over with Use(). There is one instance per request (scoped), so every
// service that asks later gets the same answer without another database lookup.
public class SessionCustomer(PolicyService policies, VehicleService vehicles) : ICurrentCustomer, ICustomerVehicles
{
    private VerifiedSession? session;

    public void Use(VerifiedSession signedIn) => session = signedIn;

    // Fails loudly when a controller forgot [SignedIn], instead of quietly having no owner.
    private VerifiedSession Session =>
        session ?? throw new InvalidOperationException("Nobody is signed in. Add [SignedIn] to the controller.");

    private bool IsOptionA => Session.Role == "customer-full";

    public string Id => IsOptionA ? $"customer:{Session.CustomerId}" : $"policy:{Session.PolicyId}";

    public Guid? PolicyId => IsOptionA ? null : Session.PolicyId;

    // T1's PolicyService already answers "may this session see this policy?"; reuse it.
    public async Task<bool> CanSeePolicyAsync(Guid policyId) => await policies.GetAsync(Session, policyId) != null;

    public const string NoActivePolicy = "no active policy on incident date";
    public const string PolicyLapsed = "policy lapsed on incident date";

    // T1 finds the version in force that day. A superseded version still counts: it was the
    // version in force on its own dates (BR-POL-05). Out of scope can't happen for the draft's own
    // policy, but if it did, a person checks it rather than the claim passing unchecked.
    public async Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate)
    {
        var version = await policies.GetVersionOnDateAsync(Session, policyId, incidentDate);
        if (version == null || version.VersionId == null)
        {
            return NoActivePolicy;
        }
        return version.Status is "lapsed" or "cancelled" ? PolicyLapsed : null;
    }

    // T1's own lists, so the incident draft follows exactly the same scope rules.
    public async Task<List<Guid>> ListVehicleIdsAsync() =>
        (await vehicles.ListAsync(Session)).Select(v => v.Id).ToList();

    public async Task<List<Guid>> ListPolicyIdsAsync() =>
        (await policies.ListAsync(Session)).Select(p => p.Id).ToList();
}
