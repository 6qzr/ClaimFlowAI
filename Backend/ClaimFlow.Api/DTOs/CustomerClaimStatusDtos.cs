namespace ClaimFlow.Api.DTOs;

// Summary of a customer's submitted claim.
public record CustomerClaimSummaryDto(
    string Reference,
    string Status,
    DateTimeOffset SubmittedAt,
    bool RequiresInformation
);

// Claim workflow history entry.
public record CustomerClaimHistoryDto(
    string Status,
    DateTimeOffset ChangedAt
);

// Claim details and status history.
public record CustomerClaimStatusDto(
    string Reference,
    string Status,
    DateTimeOffset SubmittedAt,
    bool RequiresInformation,
    IReadOnlyList<CustomerClaimHistoryDto> History
);