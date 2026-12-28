using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

// Records changes to claim and component workflow statuses.
public class ClaimAuditEntry
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    public Guid? ComponentId { get; set; }

    public Guid ActorStaffId { get; set; }

    public string ActorRole { get; set; } = "";

    public string Action { get; set; } = "";

    public ClaimStatus PreviousClaimStatus { get; set; }

    public ClaimStatus NewClaimStatus { get; set; }

    public ComponentStatus? PreviousComponentStatus { get; set; }

    public ComponentStatus? NewComponentStatus { get; set; }

    public string Reason { get; set; } = "";

    public Guid CorrelationId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}