namespace ClaimFlow.Modules.Personnel.Contracts;

public sealed record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt);
