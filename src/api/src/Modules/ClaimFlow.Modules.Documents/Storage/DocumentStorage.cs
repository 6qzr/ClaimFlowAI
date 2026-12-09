using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Modules.Documents.Storage;

// Task 1.2 of add-document-checklist-and-receipt (design D2), built by T2 as T3 cover on 9 Dec 2026.

/// <summary>A file that is safely stored: the facts <c>document_file</c> keeps about it.</summary>
public sealed record StoredFile(string Key, string ContentType, long SizeBytes, string Sha256);

/// <summary>Either a stored file, or the error code the upload is refused with (nothing is stored then).</summary>
public sealed record SaveResult(StoredFile? File, string? ErrorCode)
{
    public static SaveResult Stored(StoredFile file) => new(file, null);
    public static SaveResult Refused(string code) => new(null, code);
}

/// <summary>Where document bytes live: never in the database and never at a public address (D2).</summary>
public interface IDocumentStorage
{
    /// <summary>
    /// Checks the type from the leading bytes, then writes the content under a new generated key
    /// while computing its SHA-256. Refuses <c>unsupported_file_type</c> or <c>file_too_large</c>.
    /// </summary>
    Task<SaveResult> SaveAsync(Stream content, long maxBytes, CancellationToken ct = default);

    /// <summary>Opens a stored file for reading. Throws <see cref="FileNotFoundException"/> for an unknown key.</summary>
    Stream Open(string key);
}

/// <summary>Recognises the three allowed types by their first bytes, never by the file name (BR-DOC-02).</summary>
public static class FileSignature
{
    public const int Length = 8;

    private static readonly (string Type, byte[] Magic)[] Known =
    [
        ("application/pdf", "%PDF-"u8.ToArray()),
        ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        ("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
    ];

    public static string? Detect(ReadOnlySpan<byte> head)
    {
        foreach (var (type, magic) in Known)
            if (head.StartsWith(magic)) return type;
        return null;
    }
}

public sealed class DocumentStorageOptions
{
    public const string Section = "Documents";

    /// <summary>A private folder (a Docker volume in Compose). Required outside Development.</summary>
    public string? StoragePath { get; set; }
}

/// <summary>The first <see cref="IDocumentStorage"/>: a private folder on the API's own volume.</summary>
public sealed partial class LocalDocumentStorage(IOptions<DocumentStorageOptions> options) : IDocumentStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.StoragePath!);

    public async Task<SaveResult> SaveAsync(Stream content, long maxBytes, CancellationToken ct = default)
    {
        var head = new byte[FileSignature.Length];
        var headLength = await content.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, ct);
        var type = FileSignature.Detect(head.AsSpan(0, headLength));
        if (type is null) return SaveResult.Refused("unsupported_file_type");

        var key = Guid.NewGuid().ToString("N");
        var path = PathFor(key);
        var partial = path + ".part";
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long size = 0;
            await using (var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                head.AsSpan(0, headLength).CopyTo(buffer);
                var read = headLength;
                do
                {
                    size += read;
                    if (size > maxBytes) break; // stop reading: never fill the disk with an oversized upload
                    hash.AppendData(buffer, 0, read);
                    await file.WriteAsync(buffer.AsMemory(0, read), ct);
                } while ((read = await content.ReadAsync(buffer, ct)) > 0);
            }

            if (size > maxBytes)
            {
                File.Delete(partial);
                return SaveResult.Refused("file_too_large");
            }

            File.Move(partial, path); // a reader never sees a half-written file
            return SaveResult.Stored(new StoredFile(key, type, size, Convert.ToHexStringLower(hash.GetHashAndReset())));
        }
        catch
        {
            File.Delete(partial);
            throw;
        }
    }

    public Stream Open(string key) =>
        new FileStream(PathFor(key), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

    // Keys are generated here and are 32 hex characters, so a key can never walk out of the root.
    private string PathFor(string key) =>
        KeyPattern().IsMatch(key)
            ? Path.Combine(_root, key[..2], key)
            : throw new ArgumentException("Not a storage key.", nameof(key));

    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex KeyPattern();
}
