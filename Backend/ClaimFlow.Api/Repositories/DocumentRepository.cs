using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

// Data access for claim documents.
public interface IDocumentRepository
{
    // Returns the claim only if it belongs to this reporter.
    Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId);

    void Add(ClaimDocument document);

    Task SaveChangesAsync();
}

public class DocumentRepository(ClaimFlowContext db) : IDocumentRepository
{
    // The ownership check is part of the query: someone else's claim is simply not found.
    public Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId) =>
        db.Claims.SingleOrDefaultAsync(c => c.Id == claimId && c.ReporterId == reporterId);

    public void Add(ClaimDocument document) => db.ClaimDocuments.Add(document);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
