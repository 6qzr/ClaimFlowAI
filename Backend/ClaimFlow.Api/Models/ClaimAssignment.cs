using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

public class ClaimAssignment
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    public Guid? ComponentId { get; set; }

    public Guid? AssignedUserId { get; set; }

    public string? DepartmentCode { get; set; }

    public AssignmentType AssignmentType { get; set; }

    public AssignmentStatus Status { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
}