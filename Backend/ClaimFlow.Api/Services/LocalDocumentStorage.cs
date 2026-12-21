using System.Security.Cryptography;

namespace ClaimFlow.Api.Services;

// The first IDocumentStorage: a private folder on the API's machine.
// Files are at most 10 MB, so an upload is read into memory before it is checked and written.
public class LocalDocumentStorage(string rootFolder) : IDocumentStorage
{
    // BR-DOC-02: at most 10 MB per file. Moves to T5's upload settings when they exist.
    public const long MaxBytes = 10 * 1024 * 1024;

    // BR-DOC-02: PDF, JPEG and PNG only, recognised by their first bytes, never by the file name.
    private static readonly (string ContentType, byte[] Signature)[] AllowedTypes =
    [
        ("application/pdf", "%PDF-"u8.ToArray()),
        ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        ("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
    ];

    public async Task<SaveResult> SaveAsync(Stream content, CancellationToken ct = default)
    {
        // Read at most MaxBytes + 1: one byte over is enough to know the file is too large,
        // and an oversized upload never fills memory.
        using var memory = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(buffer, ct)) > 0)
        {
            memory.Write(buffer, 0, read);
            if (memory.Length > MaxBytes)
            {
                return new SaveResult(null, "file_too_large");
            }
        }

        var bytes = memory.ToArray();
        var contentType = DetectContentType(bytes);
        if (contentType == null)
        {
            return new SaveResult(null, "unsupported_file_type");
        }

        // A generated key, never the customer's file name: no clashes, no path tricks.
        var key = Guid.NewGuid().ToString("N");
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));

        Directory.CreateDirectory(rootFolder);
        await File.WriteAllBytesAsync(Path.Combine(rootFolder, key), bytes, ct);

        return new SaveResult(new StoredFile(key, contentType, bytes.Length, sha256), null);
    }

    public Stream Open(string key)
    {
        // Keys are 32 hex characters made by SaveAsync, so "..\appsettings.json" can never
        // reach a file outside the storage folder.
        if (!Guid.TryParseExact(key, "N", out _))
        {
            throw new ArgumentException("Not a storage key.", nameof(key));
        }

        // One exception for "not stored", whether or not anything was ever saved:
        // otherwise a missing folder would surface as DirectoryNotFoundException.
        var path = Path.Combine(rootFolder, key);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("No stored file for this key.");
        }

        return File.OpenRead(path);
    }

    public void Delete(string key)
    {
        if (!Guid.TryParseExact(key, "N", out _))
        {
            throw new ArgumentException("Not a storage key.", nameof(key));
        }

        File.Delete(Path.Combine(rootFolder, key));
    }

    private static string? DetectContentType(byte[] bytes)
    {
        foreach (var (contentType, signature) in AllowedTypes)
        {
            if (bytes.AsSpan().StartsWith(signature))
            {
                return contentType;
            }
        }

        return null;
    }
}
