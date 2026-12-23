using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// Submitting a claim and its receipt. Returns null when the claim doesn't exist OR belongs to
// someone else, so the controller answers 404.
public class SubmissionService(ISubmissionRepository submissions, DocumentService documents, ICurrentCustomer customer, TimeProvider clock)
{
    public const string FactsMissing = "facts_missing";
    public const string DocumentsMissing = "documents_missing";

    // Safe to repeat: a claim that is already submitted gives the same receipt (BR-WF-01).
    public async Task<SubmissionResult?> SubmitAsync(Guid claimId, SubmitClaimRequest request)
    {
        var claim = await submissions.FindOwnClaimAsync(claimId, customer.Id);
        if (claim == null)
        {
            return null;
        }

        if (claim.Status != ClaimStatus.Draft)
        {
            return await ReceiptAsync(claimId);
        }

        var now = clock.GetUtcNow();
        if (claim.LastActivityAt < now.AddDays(-IncidentService.ExpiryDays))
        {
            return null; // An expired draft counts as deleted (BR-INC-01).
        }

        // BR-INC-06: the date, location and description, and at least one component.
        var missingFacts = IncidentService.FactNames
            .Where(name => !claim.Facts.Any(f => f.Name == name && f.State == FactState.Confirmed))
            .ToList();
        if (claim.Components.Count == 0)
        {
            missingFacts.Add("components");
        }

        if (missingFacts.Count > 0)
        {
            return new SubmissionResult(null, FactsMissing, missingFacts);
        }

        var result = await documents.GetReadinessAsync(claimId, [.. claim.Components.Select(c => c.CategoryCode)]);
        if (result?.Readiness == null)
        {
            return result == null ? null : new SubmissionResult(null, result.ErrorCode, []);
        }

        // BR-DOC-04: complete the documents, or ask a supervisor for an exception.
        var exception = !result.Readiness.Ready;
        if (exception && !request.ExceptionRequested)
        {
            return new SubmissionResult(null, DocumentsMissing, result.Readiness.Missing);
        }

        if (exception && string.IsNullOrWhiteSpace(request.ExceptionReason))
        {
            return new SubmissionResult(null, "exception_reason_required", result.Readiness.Missing);
        }

        // The year in the reference is the year in Oman (UTC+4, no daylight saving).
        var year = now.ToOffset(TimeSpan.FromHours(4)).Year;
        claim.Reference = $"AMN-{year}-{await submissions.NextReferenceNumberAsync():D6}";
        claim.Status = ClaimStatus.Received;
        submissions.Add(new ClaimSubmission
        {
            ClaimId = claimId,
            ExceptionRequested = exception,
            ExceptionReason = exception ? request.ExceptionReason!.Trim() : null,
            SubmittedBy = customer.Id,
            SubmittedAt = now,
        });

        // If a second click was faster, nothing is saved here and its receipt is returned.
        await submissions.TrySaveAsync(claimId);
        return await ReceiptAsync(claimId);
    }

    // Null as well while the claim is still a draft: there is no receipt yet.
    public async Task<ReceiptResponse?> GetReceiptAsync(Guid claimId) => (await ReceiptAsync(claimId))?.Receipt;

    private async Task<SubmissionResult?> ReceiptAsync(Guid claimId)
    {
        var claim = await submissions.FindOwnClaimAsync(claimId, customer.Id);
        var submission = claim == null ? null : await submissions.FindSubmissionAsync(claimId);
        return submission == null
            ? null
            : new SubmissionResult(
                new ReceiptResponse(claim!.Reference!, claim.Status.ToString(), submission.SubmittedAt, submission.ExceptionRequested),
                null,
                []);
    }
}
