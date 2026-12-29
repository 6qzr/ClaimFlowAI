using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[SignedIn]
[Route("api/customer/claims")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class CustomerClaimStatusController(
    CustomerClaimStatusService service) : ControllerBase
{
    // Get all submitted claims belonging to the customer
    [HttpGet]
    [ProducesResponseType<List<CustomerClaimSummaryDto>>(
        StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerClaimSummaryDto>>> List()
    {
        var claims = await service.ListAsync();

        return Ok(claims);
    }

    // Get a specific claim and its status history
    [HttpGet("{reference}")]
    [ProducesResponseType<CustomerClaimStatusDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerClaimStatusDto>> Get(
        string reference)
    {
        var claim = await service.GetAsync(reference);

        if (claim == null)
        {
            return NotFound();
        }

        return Ok(claim);
    }
}