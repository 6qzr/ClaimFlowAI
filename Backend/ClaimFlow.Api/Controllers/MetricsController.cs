using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Dashboard numbers, counted from the claims each time. Drafts are never counted.
// TODO: only management viewers may read this. There is no sign-in yet.
[ApiController]
[Route("api/admin/metrics")]
public class MetricsController(MetricsService metrics) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(DateOnly? from, DateOnly? to, string? department, string? category)
    {
        if (from > to)
        {
            return Problem("'from' must not be after 'to'.", statusCode: 400);
        }

        return Ok(await metrics.GetAsync(from, to, department, category));
    }
}
