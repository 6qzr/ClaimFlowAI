namespace ClaimFlow.Api.Services;

// What we know about a file once it is safely stored: the values DocumentFile keeps.
public record StoredFile(string Key, string ContentType, long SizeBytes, string Sha256);

// Either the stored file, or the error code it was refused with (then nothing is stored):
// unsupported_file_type or file_too_large.
public record SaveResult(StoredFile? File, string? ErrorCode);

// Where document bytes live: never in the database, never at a public address.
// Moving to object storage later means a new implementation, not changes to callers.
public interface IDocumentStorage
{
    Task<SaveResult> SaveAsync(Stream content, CancellationToken ct = default);

    // Throws ArgumentException for a key this storage could not have generated,
    // and FileNotFoundException for a key that is not stored.
    Stream Open(string key);

    // Removes a stored file, for example when the database save after it failed.
    void Delete(string key);
}
