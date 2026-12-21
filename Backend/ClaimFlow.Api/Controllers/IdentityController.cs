using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Endpoints for a signed-in customer. Each one needs "Authorization: Bearer <token>".
// No token, a wrong token or an expired session -> 401.
[ApiController]
[Route("api/identity")]
public class IdentityController(CurrentSession currentSession, PolicyService policies) : ControllerBase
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