namespace ClaimFlow.Api.DTOs;

public class PersonnelQueueDto
{
    public Guid ClaimId { get; set; }

    public Guid? ComponentId { get; set; }

    public string ClaimReference { get; set; } = "";

    public string? ComponentName { get; set; }

    public string Status { get; set; } = "";

    public string? DepartmentCode { get; set; }
}