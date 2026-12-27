using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

public class IncidentRepository(ClaimFlowContext db) : IIncidentRepository
{
    public void Add(Claim claim) => db.Claims.Add(claim);

    // The ownership and expiry checks are part of the query: someone else's draft, or an
    // expired one, is simply not found.
    public Task<Claim?> FindOwnDraftAsync(Guid id, string reporterId, DateTimeOffset activeSince) =>
        db.Claims
            .Include(c => c.Facts)
            .Include(c => c.Messages)
            .Include(c => c.Components)
            .SingleOrDefaultAsync(c => c.Id == id
                                    && c.ReporterId == reporterId
                                    && c.Status == ClaimStatus.Draft
                                    && c.LastActivityAt >= activeSince);

    // Facts are included for the summary (the description); messages are not needed.
    public Task<List<Claim>> ListOwnDraftsAsync(string reporterId, DateTimeOffset activeSince) =>
        db.Claims
            .Include(c => c.Facts)
            .Where(c => c.ReporterId == reporterId
                     && c.Status == ClaimStatus.Draft
                     && c.LastActivityAt >= activeSince)
            .OrderByDescending(c => c.LastActivityAt)
            .ToListAsync();

    // Sent claims stay open until a later status closes them; no closing status exists yet.
    public Task<List<Claim>> ListOwnOpenClaimsAsync(string reporterId, DateTimeOffset activeSince) =>
        db.Claims
            .Include(c => c.Facts)
            .Where(c => c.ReporterId == reporterId
                     && (c.Status == ClaimStatus.Received
                         || (c.Status == ClaimStatus.Draft && c.LastActivityAt >= activeSince)))
            .ToListAsync();

    public Task<List<PolicyVersion>> ListPolicyVersionsAsync(IReadOnlyCollection<Guid> policyIds) =>
        db.PolicyVersions.Where(v => policyIds.Contains(v.PolicyId)).ToListAsync();

    public Task<List<ClaimCategory>> ListActiveCategoriesAsync() =>
        db.ClaimCategories.Where(c => c.IsActive).ToListAsync();

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
