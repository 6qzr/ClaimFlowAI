namespace ClaimFlow.Api.DTOs;

public class PersonnelLoginResponse
{
    public string Token { get; set; } = string.Empty;

    public Guid StaffId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string? DepartmentCode { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}