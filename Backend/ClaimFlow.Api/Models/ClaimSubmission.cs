namespace ClaimFlow.Api.Models;

// The moment a customer submitted their claim. One per claim: the claim's id is the key, so
// the database refuses a second submission of the same claim.
public class ClaimSubmission
{
    public Guid ClaimId { get; set; }

    // True when documents were missing and the customer asked a supervisor to look anyway
    // (BR-DOC-04); the reason is what they wrote.
    public bool ExceptionRequested { get; set; }

    public string? ExceptionReason { get; set; }

    // Set from the signed-in customer, never from the request body.
    public string SubmittedBy { get; set; } = "";

    public DateTimeOffset SubmittedAt { get; set; }
}
