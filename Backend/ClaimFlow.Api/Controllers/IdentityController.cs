using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Endpoints for a signed-in customer. Each one needs "Authorization: Bearer <token>".
// No token, a wrong token or an expired session -> 401.
[ApiController]
[Route("api/identity")]
public class IdentityController(CurrentSession currentSession, PolicyService policies, VehicleService vehicles) : ControllerBase
{
    [HttpGet("session")]
    public async Task<ActionResult<SessionResponse>> GetSession()
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        // Flags are saved as "expired licence, expired registration"; the API returns a list.
        var flags = session.Flags?.Split(", ").ToList() ?? [];
        return Ok(new SessionResponse(session.Role, session.VerificationStatus, flags, session.ExpiresAt));
    }

    // The vehicles this session may see, each with the customer's link to it.
    [HttpGet("vehicles")]
    public async Task<ActionResult<List<VehicleResponse>>> ListVehicles()
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        return Ok(await vehicles.ListAsync(session));
    }

    [HttpGet("policies")]
    public async Task<ActionResult<List<PolicySummaryResponse>>> ListPolicies()
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        return Ok(await policies.ListAsync(session));
    }

    // Who may be chosen as the driver in a claim. Optional ?date= uses the version on that date.
    [HttpGet("policies/{policyId:guid}/drivers")]
    public async Task<ActionResult<List<DriverResponse>>> ListDrivers(Guid policyId, [FromQuery] DateOnly? date)
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        var drivers = await policies.ListDriversAsync(session, policyId, date);
        return drivers == null ? NotFound() : Ok(drivers);
    }


    // The policy history: every version, oldest first.
    [HttpGet("policies/{policyId:guid}/versions")]
    public async Task<ActionResult<List<PolicyVersionResponse>>> ListVersions(Guid policyId)
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        var versions = await policies.ListVersionsAsync(session, policyId);
        return versions == null ? NotFound() : Ok(versions);
    }

    // The version in force on a date, e.g. /version?date=2026-08-15 (the incident date, for T2).
    [HttpGet("policies/{policyId:guid}/version")]
    public async Task<ActionResult<PolicyVersionResponse>> GetVersionOnDate(Guid policyId, [FromQuery] DateOnly? date)
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        if (date == null)
        {
            return Problem(title: "A date is required, e.g. ?date=2026-08-15", statusCode: StatusCodes.Status400BadRequest);
        }

        var version = await policies.GetVersionOnDateAsync(session, policyId, date.Value);
        return version == null ? NotFound() : Ok(version);
    }

    [HttpGet("policies/{policyId:guid}")]
    public async Task<ActionResult<PolicyDetailResponse>> GetPolicy(Guid policyId)
    {
        var session = await currentSession.GetAsync();
        if (session == null)
        {
            return Unauthorized();
        }

        var policy = await policies.GetAsync(session, policyId);
        return policy == null ? NotFound() : Ok(policy);
    }
}