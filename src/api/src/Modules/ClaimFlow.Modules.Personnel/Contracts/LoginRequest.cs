namespace ClaimFlow.Modules.Personnel.Contracts;

public sealed record LoginRequest(
    string Username,
    string Password);
