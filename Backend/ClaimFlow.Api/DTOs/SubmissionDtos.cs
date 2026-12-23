namespace ClaimFlow.Api.DTOs;

// When documents are missing, the customer can ask for a supervisor-review exception and say
// why (BR-DOC-04).
public record SubmitClaimRequest(bool ExceptionRequested = false, string? ExceptionReason = null);

// The customer's receipt.
public record ReceiptResponse(string Reference, string Status, DateTimeOffset SubmittedAt, bool ExceptionRequested);

// Either the receipt, or why the claim can't be submitted yet and which facts or documents
// are missing.
public record SubmissionResult(ReceiptResponse? Receipt, string? ErrorCode, List<string> Missing);
