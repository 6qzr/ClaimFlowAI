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

    // This reporter's open claims: drafts that have not expired, and sent claims not yet Resolved or Closed.
    // Facts are included, because the duplicate check reads each claim's incident date.
    Task<List<Claim>> ListOwnOpenClaimsAsync(string reporterId, DateTimeOffset activeSince);

    // Every version of these policies, to find which car each claim is about.
    Task<List<PolicyVersion>> ListPolicyVersionsAsync(IReadOnlyCollection<Guid> policyIds);

    // T5's categories that are switched on, for the customer to choose from.
    Task<List<ClaimCategory>> ListActiveCategoriesAsync();

    // The newest AI component suggestion for this claim, or null (BR-INC-08).
    Task<ComponentSuggestion?> FindLatestSuggestionAsync(Guid claimId);

    void AddSuggestion(ComponentSuggestion suggestion);

    // One of T5's settings, e.g. classification.min_confidence; null when it isn't set.
    Task<string?> FindSettingAsync(string key);

    Task SaveChangesAsync();
}
