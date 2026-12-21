namespace ClaimFlow.Api.DTOs;

// Request and response shapes for sign-in (docs/design/t1-identity-contracts.md).

// Option A: the customer types their mobile and licence number.
public record StartVerificationRequest(string? Mobile, string? LicenceNumber);

// The code itself is never returned. It is "sent by SMS" (logged in development).
public record StartVerificationResponse(Guid ChallengeId, string MaskedMobile, DateTimeOffset ExpiresAt);

public record ConfirmVerificationRequest(Guid ChallengeId, string? Code);

// The signed token replaces SessionId in #107 (scoped access).
public record ConfirmVerificationResponse(Guid SessionId, string Role, DateTimeOffset ExpiresAt);
