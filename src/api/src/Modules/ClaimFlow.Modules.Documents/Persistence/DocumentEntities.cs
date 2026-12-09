namespace ClaimFlow.Modules.Documents.Persistence;

// The five T3 tables of add-document-checklist-and-receipt ("Data ownership" in design.md).
// Built by T2 as T3 cover on 9 Dec 2026; T3 confirms every decision on return (open question 8).

/// <summary>One line of a claim's combined checklist: a document type, asked once (BR-DOC-01).</summary>
public sealed class ChecklistItem
{
    public Guid ClaimId { get; set; }

    /// <summary>A document type code from T5's configuration, for example <c>damage_photo</c> (a code, not a foreign key: D9).</summary>
    public required string DocumentType { get; set; }

    /// <summary>The confirmed components (category codes) that ask for this document.</summary>
    public List<string> RequiredBy { get; set; } = [];

    /// <summary>The largest minimum and the smallest maximum of the rules that ask for it.</summary>
    public int MinFiles { get; set; }
    public int MaxFiles { get; set; }

    public bool Mandatory { get; set; }
}

/// <summary>One status per current document, each with a plain reason (BR-DOC-03).</summary>
public enum DocumentStatus { AcceptedForIntake, NeedsReplacement, MissingInformation, ManualVerificationPending }

/// <summary>One uploaded document of a checklist type; its files are its versions (design D1).</summary>
public sealed class ClaimDocument
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public required string DocumentType { get; set; }

    /// <summary>The version the customer and the analysis see. Earlier versions stay for staff.</summary>
    public int CurrentVersion { get; set; } = 1;

    /// <summary>After upload: waiting for the automatic check (design D3).</summary>
    public DocumentStatus Status { get; set; } = DocumentStatus.ManualVerificationPending;

    public required string Reason { get; set; }
    public List<string> Flags { get; set; } = [];

    public List<DocumentFile> Files { get; } = [];
}

/// <summary>One stored file. The bytes live behind <c>IDocumentStorage</c>, never in the database (D2).</summary>
public sealed class DocumentFile
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public int Version { get; set; }

    /// <summary>The generated storage key; never the customer's file name.</summary>
    public required string StorageKey { get; set; }

    /// <summary>The customer's file name as written (Arabic included), for display only.</summary>
    public required string OriginalName { get; set; }

    /// <summary>Detected from the file's leading bytes, not from its name.</summary>
    public required string ContentType { get; set; }

    public long SizeBytes { get; set; }

    /// <summary>SHA-256 of the content, 64 lowercase hex characters.</summary>
    public required string Sha256 { get; set; }

    /// <summary>The <c>sub</c> of the token that uploaded it.</summary>
    public required string UploadedBy { get; set; }

    public DateTimeOffset UploadedAt { get; set; }
}

public enum AnalysisAiStatus { Ok, Unavailable }

/// <summary>What the AI service reported for one file. The API maps it to a status (D3); the AI decides nothing.</summary>
public sealed class DocumentAnalysis
{
    public Guid FileId { get; set; }
    public string? DetectedType { get; set; }

    /// <summary>Extracted fields with their page, as JSON.</summary>
    public string Fields { get; set; } = "{}";

    /// <summary>0 to 1, how readable the file was. Null when the AI was unavailable.</summary>
    public double? ReadQuality { get; set; }

    public List<string> Flags { get; set; } = [];
    public AnalysisAiStatus AiStatus { get; set; }
    public DateTimeOffset AnalysedAt { get; set; }
}

/// <summary>A claim's one submission. Its key on the claim makes a second one impossible (D5).</summary>
public sealed class ClaimSubmission
{
    public Guid ClaimId { get; set; }

    /// <summary>The customer asked for a supervisor-review exception for missing documents (BR-DOC-04).</summary>
    public bool ExceptionRequested { get; set; }

    public string? ExceptionReason { get; set; }
    public required string SubmittedBy { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
}
