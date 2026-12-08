namespace ClaimFlow.SharedKernel.Business;

/// <summary>
/// One transition of a claim or a component (claim-lifecycle: append-only audit trail).
/// The database rejects any update or delete of these rows.
/// </summary>
public sealed class ClaimAuditEntry
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    /// <summary>Set when the transition is a component's; null for the master claim.</summary>
    public Guid? ComponentId { get; set; }

    /// <summary>The authenticated actor; null for system actions (then the role is <c>system</c>).</summary>
    public string? ActorId { get; set; }

    public required string ActorRole { get; set; }

    public required string FromStatus { get; set; }

    public required string ToStatus { get; set; }

    public string? Reason { get; set; }

    public Guid CorrelationId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}

/// <summary>An event waiting to be published (design D4). Written in the same transaction as the change.</summary>
public sealed class OutboxEvent
{
    /// <summary>The envelope's <c>eventId</c>; consumers deduplicate on it.</summary>
    public Guid Id { get; set; }

    public required string Type { get; set; }

    public Guid? ClaimId { get; set; }

    public Guid CorrelationId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public int SchemaVersion { get; set; } = 1;

    /// <summary>The envelope's <c>payload</c>, as JSON.</summary>
    public required string Payload { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset? NextAttemptAt { get; set; }

    public string? LastError { get; set; }
}

/// <summary>An event a consumer has handled; a second delivery of the same ID is ignored.</summary>
public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }

    /// <summary>Which consumer handled it, so two consumers can each process the same event once.</summary>
    public required string Consumer { get; set; }

    public DateTimeOffset ProcessedAt { get; set; }
}

/// <summary>A stored response for an <c>Idempotency-Key</c>, kept for 24 hours (design D3).</summary>
public sealed class IdempotencyRecord
{
    /// <summary>Who sent the key (the token subject), so two clients' keys never collide.</summary>
    public required string Caller { get; set; }

    public required string Key { get; set; }

    /// <summary>Method and route template, for example <c>POST /api/documents/claims/{id}/submit</c>.</summary>
    public required string Endpoint { get; set; }

    /// <summary>SHA-256 of the request body: the same key with a different body is a conflict.</summary>
    public required string RequestHash { get; set; }

    public int StatusCode { get; set; }

    public string? ResponseBody { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
