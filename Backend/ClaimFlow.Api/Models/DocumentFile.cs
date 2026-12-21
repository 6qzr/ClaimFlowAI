using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Models;

// One uploaded file of a document. Replacing a document adds a new version and keeps
// the earlier ones. Each version number is used once per document, so two replacements
// at the same moment can't both save version 2.
[Index(nameof(DocumentId), nameof(Version), IsUnique = true)]
public class DocumentFile
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    // Filled in by EF Core when the file is loaded.
    public ClaimDocument Document { get; set; } = null!;

    // 1, 2, 3...
    public int Version { get; set; }

    // Generated name in private storage, never the customer's file name.
    public string StorageKey { get; set; } = "";

    // The customer's file name, kept as written, for display only.
    public string OriginalName { get; set; } = "";

    // Detected from the file's leading bytes, not taken from the request.
    public string ContentType { get; set; } = "";

    public long SizeBytes { get; set; }

    // Hex SHA-256 checksum of the file content.
    public string Sha256 { get; set; } = "";

    // Set from the signed-in user, never from the request body.
    public string UploadedBy { get; set; } = "";

    public DateTimeOffset UploadedAt { get; set; }
}
