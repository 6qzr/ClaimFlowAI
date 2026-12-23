using ClaimFlow.Api.Models;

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

    // T5's categories that are switched on, for the customer to choose from.
    Task<List<ClaimCategory>> ListActiveCategoriesAsync();

    Task SaveChangesAsync();
}
