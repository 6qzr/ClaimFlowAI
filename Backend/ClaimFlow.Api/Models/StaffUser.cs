namespace ClaimFlow.Api.Models;

public class StaffUser
{
    public Guid Id { get; set; }

    public required string Username { get; set; }

    public required string DisplayName { get; set; }

    // One of: supervisor, senior-supervisor, department-officer, administrator, management-viewer
    public required string Role { get; set; }

    // Only department officers have one
    public string? DepartmentCode { get; set; }

    public bool IsActive { get; set; } = true;
}
