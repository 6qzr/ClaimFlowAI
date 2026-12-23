namespace ClaimFlow.Api.Services;

// Who is calling. The API asks this, never the request body, so a customer can't
// pretend to be someone else by changing a JSON field. Controllers that use it carry
// [SignedIn], which answers 401 before the action runs when nobody is signed in.
public interface ICurrentCustomer
{
    // The owner of drafts and documents: "customer:{id}" after Option A sign-in,
    // "policy:{id}" after Option B.
    string Id { get; }

    // The one policy an Option B session may see; null after Option A.
    Guid? PolicyId { get; }

    // True when the session may see this policy (T1's scope rule, BR-ID-01 and BR-ID-02).
    Task<bool> CanSeePolicyAsync(Guid policyId);

    // Whether the policy was in force on the incident date: null when it was, otherwise the flag
    // a person must check (BR-POL-03: no version that day; BR-POL-05: the version was lapsed).
    Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate);
}
