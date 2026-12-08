namespace ClaimFlow.Modules.Incidents.Endpoints;

// The shapes of the T2 draft endpoints ("Published contracts" in design.md). Task 1.4 copies
// them into contracts/openapi/incidents.yaml. Text values match the design sample exactly.

public sealed record StartDraftRequest(Guid? VehicleId, Guid? PolicyId);
public sealed record MessageRequest(string? Text);
public sealed record FactRequest(string? Value);
public sealed record ComponentsRequest(IReadOnlyList<string>? Categories);

/// <summary>One fact with its provenance. <c>state</c> is unknown, extracted or confirmed; <c>source</c> is customer or ai.</summary>
public sealed record FactDto(string Name, string? Value, string State, string Source, string? SourceText, double? Confidence);

/// <summary>One AI-proposed component. <c>status</c> is offered or below_threshold (BR-INC-08).</summary>
public sealed record SuggestionDto(
    string Category, double Confidence, string Reason, IReadOnlyList<string> Uncertainties, string Status);

public sealed record DuplicateAlertDto(Guid ClaimId, DateOnly IncidentDate);

/// <summary>The draft summary T3 and T4 read (<c>GET /drafts/{id}</c>).</summary>
public sealed record DraftSummary(
    Guid DraftId,
    string Status,
    Guid? PolicyVersionId,
    string? PolicyStatus,
    IReadOnlyList<FactDto> Facts,
    IReadOnlyList<SuggestionDto> Suggestions,
    IReadOnlyList<string> Components,
    DuplicateAlertDto? DuplicateAlert,
    DateTimeOffset LastActivityAt);

/// <summary>An open draft the chat can offer to resume.</summary>
public sealed record OpenDraft(Guid DraftId, string Status, DateTimeOffset LastActivityAt);

/// <summary>The answer to one customer message. <c>aiStatus</c> is ok or unavailable (design D3).</summary>
public sealed record TurnResponse(
    Guid DraftId,
    string Status,
    string AiStatus,
    IReadOnlyList<FactDto> Facts,
    string Reply,
    IReadOnlyList<string> Missing,
    DuplicateAlertDto? DuplicateAlert);
