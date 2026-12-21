using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Sign-in endpoints from the T1 contract (docs/design/t1-identity-contracts.md).
[ApiController]
[Route("api/identity/verification")]
public class VerificationController(VerificationService verification) : ControllerBase
{
    // One message for every failure, so nobody can test whether a mobile or licence exists (BR-ID-03).
    public const string GenericFailure = "We couldn't verify those details";

    [HttpPost("start")]
    public async Task<ActionResult<StartVerificationResponse>> Start(StartVerificationRequest request)
    {
        var (outcome, challenge) = await verification.StartAsync(request);

        return outcome switch
        {
            StartOutcome.CodeSent => Ok(challenge),
            StartOutcome.LockedOut => Problem(title: "Too many attempts. Please try again in 15 minutes.", statusCode: StatusCodes.Status429TooManyRequests),
            _ => Problem(title: GenericFailure, statusCode: StatusCodes.Status400BadRequest),
        };
    }

    [HttpPost("confirm")]
    public async Task<ActionResult<ConfirmVerificationResponse>> Confirm(ConfirmVerificationRequest request)
    {
        var session = await verification.ConfirmAsync(request);
        return session == null
            ? Problem(title: GenericFailure, statusCode: StatusCodes.Status400BadRequest)
            : Ok(session);
    }
}
