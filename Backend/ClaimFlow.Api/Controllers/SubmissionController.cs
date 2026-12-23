using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Submitting a claim and reading its receipt (T3).
[ApiController]
[SignedIn]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[Route("api/documents/claims/{claimId:guid}/submission")]
public class SubmissionController(SubmissionService submissions) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReceiptResponse>> Submit(Guid claimId, SubmitClaimRequest request)
    {
        var result = await submissions.SubmitAsync(claimId, request);
        if (result == null)
        {
            return NotFound();
        }

        if (result.Receipt != null)
        {
            return result.Receipt;
        }

        // 409 when the claim itself isn't complete yet; 400 when the request is wrong.
        var incomplete = result.ErrorCode is SubmissionService.FactsMissing or SubmissionService.DocumentsMissing;
        return Problem(
            result.ErrorCode,
            statusCode: incomplete ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?> { ["missing"] = result.Missing });
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReceiptResponse>> Receipt(Guid claimId)
    {
        var receipt = await submissions.GetReceiptAsync(claimId);
        return receipt == null ? NotFound() : receipt;
    }
}
