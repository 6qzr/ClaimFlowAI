namespace ClaimFlow.Api.DTOs;

public record DepartmentRequest(string Code, string Name, bool IsActive = true);
