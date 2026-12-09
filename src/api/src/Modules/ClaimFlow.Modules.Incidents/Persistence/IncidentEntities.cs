namespace ClaimFlow.Modules.Incidents.Persistence;

// The four T2 tables of add-incident-draft-and-classification ("Data ownership" in design.md).
// Every row hangs off a claim in state Draft: the draft ID is the claim ID (design D1).

/// <summary>One open incident report. Its key is the ID of the shared <c>business.claim</c> row.</summary>
public sealed class IncidentDraft
{
    public Guid ClaimId { get; set; }

    /// <summary>The verified customer. Null for a policy-only session (Option B), like <c>claim.customer_id</c>.</summary>
    public Guid? ReporterId { get; set; }

    /// <summary>Null until the customer's vehicle is known.</summary>
    public Guid? VehicleId { get; set; }

    public Guid PolicyId { get; set; }

    /// <summary>The policy version in force on the incident date; set once the date is confirmed (task 2.4).</summary>
    public Guid? PolicyVersionId { get; set; }

    /// <summary>The policy status T1 reports for that date. Free text until T1's shape is agreed (open question 1).</summary>
    public string? PolicyStatus { get; set; }

    /// <summary>An earlier claim this report may duplicate (±2-day alert). An alert only, not a merge.</summary>
    public Guid? DuplicateOf { get; set; }

    /// <summary>Drafts idle for over 30 days are deleted by the daily expiry job (design D6, BR-INC-06).</summary>
    public DateTimeOffset LastActivityAt { get; set; }

    public List<IncidentFact> Facts { get; } = [];
    public List<IncidentMessage> Messages { get; } = [];
    public List<ComponentSuggestion> Suggestions { get; } = [];
}

public enum FactState { Unknown, Extracted, Confirmed }

public enum FactSource { Customer, Ai }

/// <summary>One fact per name per draft (design D2): new facts need no migration, and "unknown" is explicit.</summary>
public sealed class IncidentFact
{
    public Guid ClaimId { get; set; }

    /// <summary>A snake_case fact name, for example <c>incident_date</c> or <c>parked_or_moving</c>.</summary>
    public required string Name { get; set; }

    /// <summary>Null exactly when <see cref="State"/> is Unknown.</summary>
    public string? Value { get; set; }

    public FactState State { get; set; }
    public FactSource Source { get; set; }

    /// <summary>The customer's own words the value came from.</summary>
    public string? SourceText { get; set; }

    /// <summary>0 to 1, from the AI. Null for facts the customer typed.</summary>
    public double? Confidence { get; set; }
}

public enum MessageAuthor { Customer, Assistant }

/// <summary>One chat message, numbered per draft so the conversation replays in order.</summary>
public sealed class IncidentMessage
{
    public Guid ClaimId { get; set; }
    public int Seq { get; set; }
    public MessageAuthor Author { get; set; }
    public required string Text { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Whether a suggestion reached <c>classification.min_confidence</c> when it was made (BR-INC-08).</summary>
public enum SuggestionStatus { Offered, BelowThreshold }

/// <summary>
/// One AI-proposed component. Never a confirmation: the customer's choice becomes a
/// <c>business.claim_component</c> when they leave the draft (design D5).
/// </summary>
public sealed class ComponentSuggestion
{
    public Guid ClaimId { get; set; }

    /// <summary>A category code from T5's configuration, for example <c>windscreen</c> (a code, not a foreign key: D9).</summary>
    public required string Category { get; set; }

    public double Confidence { get; set; }

    /// <summary>The reason, citing the customer's facts.</summary>
    public required string Reason { get; set; }

    public List<string> Uncertainties { get; set; } = [];
    public SuggestionStatus Status { get; set; }
}
