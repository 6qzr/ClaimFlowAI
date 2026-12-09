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

    public DateTimeOffset CreatedAt { get; set; }

    // Drafts expire after 30 days without activity (BR-INC-01).
    public DateTimeOffset LastActivityAt { get; set; }

    public List<IncidentFact> Facts { get; set; } = [];

    public List<IncidentMessage> Messages { get; set; } = [];
}
