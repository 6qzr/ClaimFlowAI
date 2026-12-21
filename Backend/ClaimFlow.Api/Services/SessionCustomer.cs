using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Services;

// ICurrentCustomer backed by T1's signed-in session. [SignedIn] finds the session once per
// request and hands it over with Use(). There is one instance per request (scoped), so every
// service that asks later gets the same answer without another database lookup.
public class SessionCustomer(PolicyService policies) : ICurrentCustomer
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
}
