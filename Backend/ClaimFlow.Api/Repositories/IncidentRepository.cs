using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

// Data access for the incident draft. The service decides WHAT to do; this class knows
// HOW the draft is stored, so the service never writes a query itself.
public interface IIncidentRepository
{
    void Add(Claim claim);

    // Returns the draft only if it belongs to this reporter, is still a draft, and had
    // activity at or after activeSince (older drafts have expired).
    Task<Claim?> FindOwnDraftAsync(Guid id, string reporterId, DateTimeOffset activeSince);

    // This reporter's drafts that have not expired, most recently active first.
    Task<List<Claim>> ListOwnDraftsAsync(string reporterId, DateTimeOffset activeSince);

    Task SaveChangesAsync();
}

public class IncidentRepository(ClaimFlowContext db) : IIncidentRepository
{
    public void Add(Claim claim) => db.Claims.Add(claim);

    // The ownership and expiry checks are part of the query: someone else's draft, or an
    // expired one, is simply not found.
    public Task<Claim?> FindOwnDraftAsync(Guid id, string reporterId, DateTimeOffset activeSince) =>
        db.Claims
            .Include(c => c.Facts)
            .Include(c => c.Messages)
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

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
