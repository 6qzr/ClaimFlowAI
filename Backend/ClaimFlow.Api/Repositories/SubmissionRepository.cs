using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

public class SubmissionRepository(ClaimFlowContext db, EventService events) : ISubmissionRepository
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
    await using var transaction =
        await db.Database.BeginTransactionAsync();

    try
    {
        // Serialize automatic assignment decisions in PostgreSQL.
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(42540001::bigint)");
        }

        // Another request may have submitted the claim first.
        if (await db.ClaimSubmissions.AnyAsync(
            s => s.ClaimId == claimId))
        {
            await transaction.RollbackAsync();

            db.ChangeTracker.Clear();

            return false;
        }

        var submission = db.ClaimSubmissions.Local
            .Single(s => s.ClaimId == claimId);

        // Prepare the automatic supervisor assignment.
        await PersonnelAutomaticAssignment.StageAsync(
            db,
            claimId,
            submission.SubmittedAt);

        // Save submission, reference and assignment together.
        await db.SaveChangesAsync();

        // The claim's id is also the event's id, so a claim is never announced twice.
        await events.ReceiveAsync(new EventRequest(claimId, "claim.received", claimId));

        await transaction.CommitAsync();

        return true;
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        db.ChangeTracker.Clear();

        if (await db.ClaimSubmissions.AnyAsync(
            s => s.ClaimId == claimId))
        {
            return false;
        }

        throw;
    }
}
}
