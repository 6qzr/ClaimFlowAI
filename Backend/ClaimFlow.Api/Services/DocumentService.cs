using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// Uploading claim documents. Returns null when the claim doesn't exist OR belongs to someone
// else, so the controller answers 404 in both cases.
public class DocumentService(IDocumentRepository documents, IDocumentStorage storage, ICurrentCustomer customer)
{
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

        var document = new ClaimDocument
        {
            ClaimId = claim.Id,
            DocumentTypeCode = documentTypeCode,
            CurrentVersion = 1,
            Status = DocumentStatus.ManualVerificationPending,
            Reason = "Waiting for the automatic check",
        };
        document.Files.Add(new DocumentFile
        {
            Version = 1,
            StorageKey = saved.File.Key,
            // Only the name, never the folder path some browsers send.
            OriginalName = Path.GetFileName(fileName.Replace('\\', '/')),
            ContentType = saved.File.ContentType,
            SizeBytes = saved.File.SizeBytes,
            Sha256 = saved.File.Sha256,
            UploadedBy = customer.Id,
            UploadedAt = DateTimeOffset.UtcNow,
        });

        documents.Add(document);
        await documents.SaveChangesAsync();

        var file = document.Files[0];
        return new UploadResult(
            new DocumentResponse(
                document.Id,
                document.DocumentTypeCode,
                document.CurrentVersion,
                document.Status.ToString(),
                document.Reason,
                new FileResponse(file.Version, file.OriginalName, file.ContentType, file.SizeBytes, file.UploadedAt)),
            null);
    }
}
