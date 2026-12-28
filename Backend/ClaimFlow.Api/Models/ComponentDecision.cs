using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

// Stores the final human decision for a claim component.
public class ComponentDecision
{
    public Guid Id { get; set; }

    public Guid ComponentId { get; set; }

    public Guid AssignmentId { get; set; }

    public Guid DecidedBy { get; set; }

    public ComponentStatus Decision { get; set; }

    public string Reason { get; set; } = "";

    public DateTimeOffset DecidedAt { get; set; }
}