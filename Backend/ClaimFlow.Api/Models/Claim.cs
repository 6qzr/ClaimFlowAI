using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

// A motor claim. It starts as a draft while the customer describes the incident (T2);
// later owners add their own columns and statuses in their own migrations.
public class Claim
{
    public Guid Id { get; set; }

    public ClaimStatus Status { get; set; }

    // Set from the signed-in customer, never from the request body.
    public string ReporterId { get; set; } = "";

    // The number the customer keeps, such as AMN-2026-000123 (BR-WF-01). Null while the claim
    // is a draft; given once, at submission (T3).
    public string? Reference { get; set; }

    // The policy the claim is made under. Set at once after an Option B sign-in (the session
    // has one policy); after Option A the customer chooses one of theirs. Null until then.
    public Guid? PolicyId { get; set; }

    // Why the policy needs a person to check it (BR-POL-03, BR-POL-05), e.g. "no active policy
    // on incident date". Null when the policy was in force, or before the date and policy are known.
    // Worked out again whenever the incident date or the policy changes (BR-POL-02).
    public string? PolicyFlag { get; set; }

    // The car the incident happened to, as the customer chose it (or the only car they may see).
    // After Option A it decides the policy: the one covering this car on the incident date.
    public Guid? VehicleId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Drafts expire after 30 days without activity (BR-INC-01).
    public DateTimeOffset LastActivityAt { get; set; }

    public List<IncidentFact> Facts { get; set; } = [];

    public List<IncidentMessage> Messages { get; set; } = [];

    // What was damaged, as the customer confirmed it (BR-INC-04).
    public List<ClaimComponent> Components { get; set; } = [];
}
