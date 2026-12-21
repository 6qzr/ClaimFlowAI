namespace ClaimFlow.Api.DTOs;

// Request and response shapes for sign-in (docs/design/t1-identity-contracts.md).

// Method "A": the customer types their mobile and licence number.
// Method "B": the customer types only a policy number.
public record StartVerificationRequest(string? Method, string? Mobile, string? LicenceNumber, string? PolicyNumber);

// The code itself is never returned. It is "sent by SMS" (logged in development).
public record StartVerificationResponse(Guid ChallengeId, string MaskedMobile, DateTimeOffset ExpiresAt);

public record ConfirmVerificationRequest(Guid ChallengeId, string? Code);

// Token: send it back on every request as "Authorization: Bearer <token>".
public record ConfirmVerificationResponse(string Token, string Role, DateTimeOffset ExpiresAt);