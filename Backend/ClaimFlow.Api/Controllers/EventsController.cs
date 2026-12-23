using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// TODO: only other modules and administrators may call this. There is no sign-in yet,
// so until then it works in Development only.
[ApiController]
[DevelopmentOnly]
[Route("api/admin/events")]
public class EventsController(EventService events) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Receive(EventRequest request) => await events.ReceiveAsync(request) switch
    {
        EventResult.Saved => Accepted(request),
        EventResult.Duplicate => Ok(request),
        EventResult.ClaimNotFound => NotFound(),
        EventResult.MissingId => Problem("eventId is required.", statusCode: 400),
        _ => Problem("Unknown event type.", statusCode: 400),
    };
}
