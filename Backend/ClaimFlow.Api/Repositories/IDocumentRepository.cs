using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Repositories;

// Data access for claim documents.
public interface IDocumentRepository
{
    // Returns the claim only if it belongs to this reporter.
    Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId);

    void Add(ClaimDocument document);

    Task SaveChangesAsync();
}
