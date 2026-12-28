namespace ClaimFlow.Api.DTOs;

// What the API returns for a draft: the claim, its facts and its conversation.
// Enums are sent as text ("Unknown", "Customer") to match the contract (#98).
// PolicyId is null until the customer has chosen a policy (always set after Option B).
// PolicyFlag says why a person must check the policy (BR-POL-03, BR-POL-05); null when it's fine.
// VehicleId is null until the customer has said which car it was.
public record DraftResponse(
    Guid Id,
    string Status,
    Guid? PolicyId,
    string? PolicyFlag,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    List<FactResponse> Facts,
    List<MessageResponse> Messages,
    List<string> Components,
    Guid? VehicleId);

// One line per open draft in the "continue where you left off" list. The full draft
// comes from GET /drafts/{id}; Description is null until the customer gives one.
public record DraftSummary(Guid Id, Guid? PolicyId, DateTimeOffset CreatedAt, DateTimeOffset LastActivityAt, string? Description);

public record FactResponse(string Name, string? Value, string State, string Source, string? SourceText);

public record MessageResponse(int Seq, string Author, string Text, DateTimeOffset CreatedAt);

public record AddMessageRequest(string Text);

public record SetFactRequest(string? Value);

public record SetPolicyRequest(Guid PolicyId);

// The car the incident happened to; one of the cars the customer may see.
public record SetVehicleRequest(Guid VehicleId);

// A category the customer can choose as a component, e.g. { "code": "windscreen", "name": "Windscreen" }.
public record CategoryResponse(string Code, string Name);

// The full list of components the customer confirmed; it replaces the previous list.
public record SetComponentsRequest(List<string> CategoryCodes);

// One of the customer's own open claims that may be the same incident (BR-INC-05).
// Reference is null while it is still a draft; IncidentDate is YYYY-MM-DD.
public record PossibleDuplicateResponse(Guid Id, string Status, string? Reference, string IncidentDate, string? Description);

// What the policy on the incident date may not cover (BR-COV-02, BR-COV-06). ProductCode is null
// when it isn't known yet (no policy, no date, or no version that day); NotCovered is then empty.
public record CoverageResponse(string? ProductCode, List<string> NotCovered);

// BR-INC-08. Available is false when the AI couldn't answer; the chat then shows the normal list.
public record ComponentSuggestionsResponse(bool Available, List<SuggestedComponent> Suggestions);

public record SuggestedComponent(string Code, string Name, decimal Confidence);
