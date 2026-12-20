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
