namespace ClaimFlow.Api.DTOs;

// What the API returns for an uploaded document. The storage key stays on the server.
public record DocumentResponse(
    Guid Id,
    string DocumentTypeCode,
    int CurrentVersion,
    string Status,
    string? Reason,
    FileResponse CurrentFile);

public record FileResponse(int Version, string OriginalName, string ContentType, long SizeBytes, DateTimeOffset UploadedAt);

// Either the document, or why the file was refused (unsupported_file_type, file_too_large).
public record UploadResult(DocumentResponse? Document, string? ErrorCode);

// One line of the combined checklist: a document type (or its alternative), how many files it
// needs, and the documents already uploaded for it.
public record ChecklistItemResponse(
    string DocumentTypeCode,
    string? Alternative,
    int MinFiles,
    int MaxFiles,
    bool Complete,
    List<ChecklistDocument> Documents);

public record ChecklistDocument(Guid Id, string DocumentTypeCode, int CurrentVersion, string Status, string? Reason);

// Either the checklist, or why it couldn't be built (unknown_category).
public record ChecklistResult(List<ChecklistItemResponse>? Items, string? ErrorCode);

// Whether the claim's documents are ready for intake: every checklist line complete. Lists what
// is still missing, what must be replaced, and how many files wait for a person (BR-DOC-04).
public record ReadinessResponse(bool Ready, List<string> Missing, List<string> NeedsReplacement, int PendingVerification);

public record ReadinessResult(ReadinessResponse? Readiness, string? ErrorCode);
