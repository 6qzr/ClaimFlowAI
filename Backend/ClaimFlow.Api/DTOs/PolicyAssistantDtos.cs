namespace ClaimFlow.Api.DTOs;

// docs/design/t2-policy-assistant.md, section 3.
public record PolicyQuestionRequest(string? Question, Guid? PolicyId);

public record PolicyAnswerResponse(string Status, string Answer, List<PolicyCitation> Citations, string PolicyNumber, string ProductCode);

public record PolicyCitation(string Clause, string Title, string Quote);
