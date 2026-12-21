using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Repositories;

// Data access for claim documents.
public interface IDocumentRepository
{
    // Returns the claim only if it belongs to this reporter.
    Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId);

    // Returns the document, with its files, only if its claim belongs to this reporter.
    Task<ClaimDocument?> FindOwnDocumentAsync(Guid documentId, string reporterId);

    Task<List<ClaimDocument>> GetForClaimAsync(Guid claimId);

    void Add(ClaimDocument document);

    Task SaveChangesAsync();
}
