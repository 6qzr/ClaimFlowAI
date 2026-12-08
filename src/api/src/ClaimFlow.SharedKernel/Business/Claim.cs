namespace ClaimFlow.SharedKernel.Business;

/// <summary>Master claim states (claim-lifecycle spec).</summary>
public enum ClaimStatus
{
    Draft,
    DocumentsPending,
    Received,
    SupervisorReview,
    DepartmentalProcessing,
    AwaitingInformation,
    Resolved,
    Closed,
}

/// <summary>Component states (claim-lifecycle spec). Approved, Rejected and Closed are human-only.</summary>
public enum ComponentStatus
{
    PendingRouting,
    InDepartment,
    AwaitingInformation,
    Approved,
    Rejected,
    Closed,
}

/// <summary>
/// The shared claim row. T2 creates it in Draft (the draft ID is the claim ID), T3 sets the
/// reference on submission, T4 moves it through review. Status changes go through the
/// transition policy (design D1, task 2.5), never by setting <see cref="Status"/> directly.
/// </summary>
public sealed class Claim
{
    public Guid Id { get; set; }

    /// <summary><c>AMN-YYYY-NNNNNN</c> (BR-WF-01). Null until submission; unique once set.</summary>
    public string? Reference { get; set; }

    public ClaimStatus Status { get; set; }

    /// <summary>The state to return to while the claim is Awaiting information; null otherwise.</summary>
    public ClaimStatus? AwaitingFrom { get; set; }

    /// <summary>Session scope (design D5): the policy is always known; the customer only for Option A.</summary>
    public Guid PolicyId { get; set; }

    public Guid? CustomerId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>PostgreSQL <c>xmin</c>: two writers of the same claim cannot both succeed.</summary>
    public uint Version { get; set; }

    public List<ClaimComponent> Components { get; } = [];
}

/// <summary>One confirmed component of a claim, with its own status.</summary>
public sealed class ClaimComponent
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    /// <summary>T5's category code (for example <c>windscreen</c>), stored without a foreign key (D9).</summary>
    public required string CategoryCode { get; set; }

    public ComponentStatus Status { get; set; }

    public ComponentStatus? AwaitingFrom { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public uint Version { get; set; }
}
