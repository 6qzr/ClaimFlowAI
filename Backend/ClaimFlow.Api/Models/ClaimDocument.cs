using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

// One document a claim needs, such as a police report or one damage photograph.
// Each upload or replacement of it is a DocumentFile version.
public class ClaimDocument
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    // Filled in by EF Core when the document is loaded.
    public Claim Claim { get; set; } = null!;

    // T5's document type code, such as police_report. A plain code until T5's DocumentType
    // table exists (ERD open question 3), then it can become a foreign key.
    public string DocumentTypeCode { get; set; } = "";

    // The version number of the file currently in use; older versions stay for staff.
    public int CurrentVersion { get; set; }

    // Exactly one status, with a plain reason (BR-DOC-03).
    public DocumentStatus Status { get; set; }

    public string? Reason { get; set; }

    public List<DocumentFile> Files { get; set; } = [];
}
