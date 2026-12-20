using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/events")]
public class EventsController : ControllerBase
{
    // Stub: we do not save anything, we just answer "accepted".
    [HttpPost]
    public IActionResult Receive(EventRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Type))
        {
            return Problem("Type is required.", statusCode: 400);
        }

        return Accepted(new { eventId = Guid.NewGuid(), request.Type, request.ClaimId });
    }
}
