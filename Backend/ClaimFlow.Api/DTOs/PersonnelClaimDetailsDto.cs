namespace ClaimFlow.Api.DTOs;

public class PersonnelClaimDetailsDto
{
    public Guid ClaimId { get; set; }

    public string ClaimReference { get; set; } = "";

    public string Status { get; set; } = "";

    public string IncidentDate { get; set; } = "";

    public string Location { get; set; } = "";

    public string Description { get; set; } = "";

    public bool IsEscalated { get; set; }

    public List<PersonnelComponentDto> Components { get; set; } = new();

    public List<PersonnelEvidenceDto> Documents { get; set; } = new();
}