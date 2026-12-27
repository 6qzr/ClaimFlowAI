using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// TODO: only other modules and administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/events")]
public class EventsController : ControllerBase
{
    private readonly ClaimFlowContext db;

    public EventsController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(EventRequest request)
    {
        // The text the customer reads. null means this event does not notify anyone.
        (string Title, string Body)? message;
        switch (request.Type)
        {
            case "claim.received":
                message = ("Claim received", "We received your claim. This is not an approval.");
                break;
            case "claim.documents_requested":
                message = ("Documents needed", "Please upload the documents we asked for.");
                break;
            case "claim.status_changed":
                message = ("Claim status changed", "Your claim has a new status.");
                break;
            case "claim.closed":
                message = ("Claim closed", "Your claim is closed.");
                break;
            case "component.routed":
                message = null;
                break;
            default:
                return Problem("Unknown event type.", statusCode: 400);
        }

        if (request.EventId == Guid.Empty)
        {
            return Problem("eventId is required.", statusCode: 400);
        }

        // Already received: answer OK and do nothing
        if (await db.ClaimEvents.AnyAsync(e => e.Id == request.EventId))
        {
            return Ok(request);
        }

        var claim = await db.Claims.FindAsync(request.ClaimId);
        if (claim == null)
        {
            return NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        db.ClaimEvents.Add(new ClaimEvent
        {
            Id = request.EventId,
            Type = request.Type,
            ClaimId = claim.Id,
            ReceivedAt = now,
        });

        if (message != null)
        {
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                EventId = request.EventId,
                ClaimId = claim.Id,
                RecipientId = claim.ReporterId,
                Title = message.Value.Title,
                Body = message.Value.Body,
                CreatedAt = now,
            });
        }

        // One save, so the event and its notification are stored together or not at all
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two copies arrived together and the other one was saved first
            if (await db.ClaimEvents.AnyAsync(e => e.Id == request.EventId))
            {
                return Ok(request);
            }

            throw;
        }

        return Accepted(request);
    }
}
