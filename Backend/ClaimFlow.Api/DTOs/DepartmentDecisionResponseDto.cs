namespace ClaimFlow.Api.DTOs;

public class DepartmentDecisionResponseDto
{
    public Guid ClaimId { get; set; }

    public Guid ComponentId { get; set; }

    public string ClaimReference { get; set; } = "";

    public string ClaimStatus { get; set; } = "";

    public string ComponentStatus { get; set; } = "";

    public string DepartmentCode { get; set; } = "";

    public string Action { get; set; } = "";
}