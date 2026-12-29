using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClaimFlow.Api.Controllers;

// The policy assistant for customers (docs/design/t2-policy-assistant.md, section 3).
[ApiController]
[SignedIn]
[Route("api/assistant")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class AssistantController(PolicyAssistantService assistant) : ControllerBase
{
    // Always 200 once the question is accepted: "unknown", "out_of_scope" and "unavailable" are
    // normal answers the chat shows. 10 questions a minute per session, then 429.
    [HttpPost("policy-questions")]
    [EnableRateLimiting("policy-questions")]
    [ProducesResponseType<PolicyAnswerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<PolicyAnswerResponse>> Ask(PolicyQuestionRequest request)
    {
        var (outcome, answer) = await assistant.AskAsync(request.Question, request.PolicyId);
        return outcome switch
        {
            PolicyAssistantService.Outcome.BadQuestion =>
                Problem($"Ask a question of 1 to {PolicyAssistantService.MaxQuestionLength} characters.", statusCode: StatusCodes.Status400BadRequest),
            PolicyAssistantService.Outcome.ChoosePolicy =>
                Problem("Choose which policy the question is about.", statusCode: StatusCodes.Status400BadRequest),
            PolicyAssistantService.Outcome.NotFound => NotFound(),
            _ => Ok(answer),
        };
    }
}
