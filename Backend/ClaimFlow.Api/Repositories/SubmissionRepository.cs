using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

public class SubmissionRepository(ClaimFlowContext db) : ISubmissionRepository
{
    public Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId) =>
        db.Claims
            .Include(c => c.Facts)
            .Include(c => c.Components)
            .SingleOrDefaultAsync(c => c.Id == claimId && c.ReporterId == reporterId);

    public Task<ClaimSubmission?> FindSubmissionAsync(Guid claimId) =>
        db.ClaimSubmissions.SingleOrDefaultAsync(s => s.ClaimId == claimId);

    public async Task<long> NextReferenceNumberAsync() =>
        (await db.Database.SqlQuery<long>($"SELECT nextval('claim_reference_seq') AS \"Value\"").ToListAsync()).Single();

    public void Add(ClaimSubmission submission) => db.ClaimSubmissions.Add(submission);

    public async Task<bool> TrySaveAsync(Guid claimId)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            if (await db.ClaimSubmissions.AnyAsync(s => s.ClaimId == claimId))
            {
                return false;
            }

            throw; // Some other failure: don't hide it.
        }
    }
}
