using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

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

public class DocumentRepository(ClaimFlowContext db) : IDocumentRepository
{
    // The ownership check is part of the query: someone else's claim is simply not found.
    public Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId) =>
        db.Claims.SingleOrDefaultAsync(c => c.Id == claimId && c.ReporterId == reporterId);

    public Task<ClaimDocument?> FindOwnDocumentAsync(Guid documentId, string reporterId) =>
        db.ClaimDocuments
            .Include(d => d.Files)
            .SingleOrDefaultAsync(d => d.Id == documentId && d.Claim.ReporterId == reporterId);

    public Task<List<ClaimDocument>> GetForClaimAsync(Guid claimId) =>
        db.ClaimDocuments.Where(d => d.ClaimId == claimId).ToListAsync();

    public void Add(ClaimDocument document) => db.ClaimDocuments.Add(document);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
