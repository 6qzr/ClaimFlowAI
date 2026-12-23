using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// The mock inbox. A customer only ever sees their own messages.
[ApiController]
[SignedIn]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly ClaimFlowContext db;
    private readonly ICurrentCustomer customer;

    public NotificationsController(ClaimFlowContext context, ICurrentCustomer currentCustomer)
    {
        db = context;
        customer = currentCustomer;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var messages = await db.Notifications
            .Where(n => n.RecipientId == customer.Id)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
        return Ok(messages);
    }
}
