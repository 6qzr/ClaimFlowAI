namespace ClaimFlow.Api.Models;

// One document that a claim category needs
public class ChecklistRule
{
    public required string CategoryCode { get; set; }

    public required string DocumentTypeCode { get; set; }

    public int MinFiles { get; set; }

    public int MaxFiles { get; set; }

    // Another document type that also counts, for example "incident_report"
    public string? Alternative { get; set; }
}
