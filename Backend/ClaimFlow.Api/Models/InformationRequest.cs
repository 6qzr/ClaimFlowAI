using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

public class InformationRequest
{
    public Guid Id { get; set; }

    public Guid AssignmentId { get; set; }

    public Guid RequestedBy { get; set; }

    public string Description { get; set; } = "";

    public ComponentStatus PreviousStatus { get; set; }

    public ClaimStatus PreviousClaimStatus { get; set; }

    public InformationRequestStatus Status { get; set; }

    public DateTimeOffset RequestedAt { get; set; }

    public DateTimeOffset DueAt { get; set; }

    public DateTimeOffset? RespondedAt { get; set; }
}