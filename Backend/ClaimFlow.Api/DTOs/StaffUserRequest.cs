namespace ClaimFlow.Api.DTOs;

public record StaffUserRequest(string Username, string DisplayName, string Role, string? DepartmentCode, bool IsActive = true);
