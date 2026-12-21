namespace ClaimFlow.Api.DTOs;

public class PersonnelStaffFixture
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public string Role { get; set; } = "";

    public string? DepartmentCode { get; set; }

    public bool IsActive { get; set; }
}