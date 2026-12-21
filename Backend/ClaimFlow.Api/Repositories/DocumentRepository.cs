using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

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
