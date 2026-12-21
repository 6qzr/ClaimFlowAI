namespace ClaimFlow.Api.Enums;

// Exactly one status per document (BR-DOC-03). A new upload waits for the automatic check,
// so ManualVerificationPending comes first and is the default.
public enum DocumentStatus
{
    ManualVerificationPending,
    AcceptedForIntake,
    NeedsReplacement,
    MissingInformation
}
