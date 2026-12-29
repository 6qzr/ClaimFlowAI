using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public class CustomerClaimStatusService(
    ClaimFlowContext db,
    ICurrentCustomer customer)
{
    // Return only claims submitted by the signed-in customer
    public async Task<List<CustomerClaimSummaryDto>> ListAsync()
    {
        var claims = await (
            from claim in db.Claims.AsNoTracking()

            join submission in db.ClaimSubmissions.AsNoTracking()
                on claim.Id equals submission.ClaimId

            where claim.ReporterId == customer.Id
                && claim.Reference != null
                && claim.Status != ClaimStatus.Draft

            

            select new
            {
                claim.Reference,
                claim.Status,
                submission.SubmittedAt,

                RequiresInformation =
                    claim.Status == ClaimStatus.AwaitingInformation ||
                    claim.Components.Any(component =>
                        component.Status ==
                        ComponentStatus.AwaitingInformation)
            }
        ).ToListAsync();

          return claims
           .OrderByDescending(claim => claim.SubmittedAt)
           .Select(claim =>
            new CustomerClaimSummaryDto(
                claim.Reference!,
                claim.Status.ToString(),
                claim.SubmittedAt,
                claim.RequiresInformation
            )
        ).ToList();
    }

    // Return the selected claim and its workflow history.
    public async Task<CustomerClaimStatusDto?> GetAsync(
        string reference)
    {
        var claim = await (
            from item in db.Claims.AsNoTracking()

            join submission in db.ClaimSubmissions.AsNoTracking()
                on item.Id equals submission.ClaimId

            where item.ReporterId == customer.Id
                && item.Reference == reference
                && item.Status != ClaimStatus.Draft

            select new
            {
                item.Id,
                item.Reference,
                item.Status,
                submission.SubmittedAt,

                RequiresInformation =
                    item.Status == ClaimStatus.AwaitingInformation ||
                    item.Components.Any(component =>
                        component.Status ==
                        ComponentStatus.AwaitingInformation)
            }
        ).SingleOrDefaultAsync();

        // Do not expose another customer's claim.
        if (claim == null)
        {
            return null;
        }

        // Read only actual changes to the claim status.
        var auditEntries = await db.ClaimAuditEntries
            .AsNoTracking()
            .Where(entry =>
                entry.ClaimId == claim.Id &&
                entry.PreviousClaimStatus != entry.NewClaimStatus)
            
            .Select(entry => new
            {
                entry.Id,
                entry.NewClaimStatus,
                entry.CreatedAt
            })
            .ToListAsync();

        // The claim starts as Received when submitted.
        var history = new List<CustomerClaimHistoryDto>
        {
            new(
                ClaimStatus.Received.ToString(),
                claim.SubmittedAt
            )
        };

        foreach (var entry in auditEntries
          .OrderBy(entry => entry.CreatedAt)
          .ThenBy(entry => entry.Id))
        {
            history.Add(new CustomerClaimHistoryDto(
                entry.NewClaimStatus.ToString(),
                entry.CreatedAt
            ));
        }

        return new CustomerClaimStatusDto(
            claim.Reference!,
            claim.Status.ToString(),
            claim.SubmittedAt,
            claim.RequiresInformation,
            history
        );
    }
}