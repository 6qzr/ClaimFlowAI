using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Repositories;

// Data access for claim submissions and receipts.
public interface ISubmissionRepository
{
    // Returns the claim, with its facts and components, only if it belongs to this reporter.
    Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId);

    Task<ClaimSubmission?> FindSubmissionAsync(Guid claimId);

    // Never gives the same number twice, even to two claims submitted at the same moment.
    Task<long> NextReferenceNumberAsync();

    void Add(ClaimSubmission submission);

    // Returns false when another request submitted this claim first. The unsaved changes are
    // dropped, so the next read shows what that request saved.
    Task<bool> TrySaveAsync(Guid claimId);
}
