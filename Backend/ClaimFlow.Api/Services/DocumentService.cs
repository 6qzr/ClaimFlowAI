using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

// Uploading and replacing claim documents, and the combined checklist. Returns null when the
// claim or document doesn't exist OR belongs to someone else, so the controller answers 404.
public class DocumentService(IDocumentRepository documents, IDocumentStorage storage, ICurrentCustomer customer)
{
    public const string ReplacedAtTheSameTime = "replaced_at_the_same_time";

    public async Task<UploadResult?> UploadAsync(Guid claimId, string documentTypeCode, string fileName, Stream content)
    {
        var claim = await documents.FindOwnClaimAsync(claimId, customer.Id);
        if (claim == null)
        {
            return null;
        }

        var saved = await storage.SaveAsync(content);
        if (saved.File == null)
        {
            return new UploadResult(null, saved.ErrorCode);
        }

        var (status, reason) = MockDocumentCheck.Check(fileName);
        var document = new ClaimDocument
        {
            ClaimId = claim.Id,
            DocumentTypeCode = documentTypeCode,
            CurrentVersion = 1,
            Status = status,
            Reason = reason,
        };
        document.Files.Add(NewFile(1, saved.File, fileName));

        documents.Add(document);
        await SaveOrDeleteFileAsync(saved.File.Key);
        return new UploadResult(ToResponse(document), null);
    }

    // A replacement is the next version of the same document. Older versions stay for staff,
    // and the new file is checked again.
    public async Task<UploadResult?> ReplaceAsync(Guid documentId, string fileName, Stream content)
    {
        var document = await documents.FindOwnDocumentAsync(documentId, customer.Id);
        if (document == null)
        {
            return null;
        }

        var saved = await storage.SaveAsync(content);
        if (saved.File == null)
        {
            return new UploadResult(null, saved.ErrorCode);
        }

        document.CurrentVersion++;
        (document.Status, document.Reason) = MockDocumentCheck.Check(fileName);
        document.Files.Add(NewFile(document.CurrentVersion, saved.File, fileName));

        try
        {
            await SaveOrDeleteFileAsync(saved.File.Key);
        }
        catch (DbUpdateException)
        {
            // Two replacements at the same moment both pick the next version; the unique
            // index refuses the second one, so tell that customer to try again.
            return new UploadResult(null, ReplacedAtTheSameTime);
        }

        return new UploadResult(ToResponse(document), null);
    }

    // One combined checklist for all the claim's categories (BR-DOC-01): a document two
    // categories share, such as the vehicle registration, is listed and uploaded once.
    public async Task<ChecklistResult?> GetChecklistAsync(Guid claimId, string[] categories)
    {
        var claim = await documents.FindOwnClaimAsync(claimId, customer.Id);
        if (claim == null)
        {
            return null;
        }

        if (categories.Any(c => !DocumentRules.ByCategory.ContainsKey(c)))
        {
            return new ChecklistResult(null, "unknown_category");
        }

        var uploaded = await documents.GetForClaimAsync(claim.Id);
        var items = categories
            .SelectMany(c => DocumentRules.ByCategory[c])
            .GroupBy(r => r.DocumentTypeCode)
            .Select(g =>
            {
                // Theft needs the police report itself, so an alternative only stays when
                // every category that lists this document allows it.
                var alternatives = g.Select(r => r.Alternative).Distinct().ToList();
                var alternative = alternatives.Count == 1 ? alternatives[0] : null;
                var docs = uploaded.Where(d => d.DocumentTypeCode == g.Key || d.DocumentTypeCode == alternative).ToList();
                var minFiles = g.Max(r => r.MinFiles);
                // A document that needs replacement doesn't count until it is replaced.
                var usable = docs.Count(d => d.Status != DocumentStatus.NeedsReplacement);
                return new ChecklistItemResponse(
                    g.Key,
                    alternative,
                    minFiles,
                    g.Max(r => r.MaxFiles),
                    usable >= minFiles,
                    [.. docs.Select(d => new ChecklistDocument(d.Id, d.DocumentTypeCode, d.CurrentVersion, d.Status.ToString(), d.Reason))]);
            })
            .ToList();

        return new ChecklistResult(items, null);
    }

    // Built from the checklist, so both always agree on what "complete" means.
    public async Task<ReadinessResult?> GetReadinessAsync(Guid claimId, string[] categories)
    {
        var checklist = await GetChecklistAsync(claimId, categories);
        if (checklist == null)
        {
            return null;
        }

        if (checklist.Items == null)
        {
            return new ReadinessResult(null, checklist.ErrorCode);
        }

        var items = checklist.Items;
        return new ReadinessResult(new ReadinessResponse(
            items.All(i => i.Complete),
            [.. items.Where(i => !i.Complete).Select(i => i.DocumentTypeCode)],
            [.. items.Where(i => i.Documents.Any(d => d.Status == nameof(DocumentStatus.NeedsReplacement))).Select(i => i.DocumentTypeCode)],
            items.SelectMany(i => i.Documents).Count(d => d.Status == nameof(DocumentStatus.ManualVerificationPending))), null);
    }

    // The file is written before the database. If the save fails, remove the file again so
    // nothing is left in the storage folder without a row pointing at it.
    private async Task SaveOrDeleteFileAsync(string key)
    {
        try
        {
            await documents.SaveChangesAsync();
        }
        catch
        {
            storage.Delete(key);
            throw;
        }
    }

    private DocumentFile NewFile(int version, StoredFile stored, string fileName) => new()
    {
        Version = version,
        StorageKey = stored.Key,
        // Only the name, never the folder path some browsers send.
        OriginalName = Path.GetFileName(fileName.Replace('\\', '/')),
        ContentType = stored.ContentType,
        SizeBytes = stored.SizeBytes,
        Sha256 = stored.Sha256,
        UploadedBy = customer.Id,
        UploadedAt = DateTimeOffset.UtcNow,
    };

    private static DocumentResponse ToResponse(ClaimDocument document)
    {
        var file = document.Files.Single(f => f.Version == document.CurrentVersion);
        return new DocumentResponse(
            document.Id,
            document.DocumentTypeCode,
            document.CurrentVersion,
            document.Status.ToString(),
            document.Reason,
            new FileResponse(file.Version, file.OriginalName, file.ContentType, file.SizeBytes, file.UploadedAt));
    }
}
