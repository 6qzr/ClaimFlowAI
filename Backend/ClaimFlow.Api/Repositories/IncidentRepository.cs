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

    // A sent claim stays open through every workflow status (review, department, awaiting
    // information) until it is Resolved or Closed. Listing the closed ones, not the open ones,
    // means a status added later counts as open, so a duplicate is never missed by accident.
    public Task<List<Claim>> ListOwnOpenClaimsAsync(string reporterId, DateTimeOffset activeSince) =>
        db.Claims
            .Include(c => c.Facts)
            .Where(c => c.ReporterId == reporterId
                     && c.Status != ClaimStatus.Resolved
                     && c.Status != ClaimStatus.Closed
                     && (c.Status != ClaimStatus.Draft || c.LastActivityAt >= activeSince))
            .ToListAsync();

    public Task<List<PolicyVersion>> ListPolicyVersionsAsync(IReadOnlyCollection<Guid> policyIds) =>
        db.PolicyVersions.Where(v => policyIds.Contains(v.PolicyId)).ToListAsync();

    public Task<List<ClaimCategory>> ListActiveCategoriesAsync() =>
        db.ClaimCategories.Where(c => c.IsActive).ToListAsync();

    public Task<ComponentSuggestion?> FindLatestSuggestionAsync(Guid claimId) =>
        db.ComponentSuggestions
            .Where(s => s.ClaimId == claimId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();

    public void AddSuggestion(ComponentSuggestion suggestion) => db.ComponentSuggestions.Add(suggestion);

    public Task<string?> FindSettingAsync(string key) =>
        db.Settings.Where(s => s.Key == key).Select(s => s.Value).SingleOrDefaultAsync();

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
