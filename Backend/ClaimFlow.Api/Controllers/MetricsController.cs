using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// Dashboard numbers, counted from the claims each time. Drafts are never counted.
// TODO: only management viewers may read this. There is no sign-in yet.
[ApiController]
[Route("api/admin/metrics")]
public class MetricsController : ControllerBase
{
    // Claim dates are Oman dates
    private static readonly TimeSpan Oman = TimeSpan.FromHours(4);

    private readonly ClaimFlowContext db;

    public MetricsController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpGet]
    public async Task<IActionResult> Get(DateOnly? from, DateOnly? to, string? department)
    {
        if (from > to)
        {
            return Problem("'from' must not be after 'to'.", statusCode: 400);
        }

        // shortcut: reads every submitted claim and filters here; move into SQL when there are thousands
        var submitted = await (
            from s in db.ClaimSubmissions
            join c in db.Claims on s.ClaimId equals c.Id
            select new { s.SubmittedAt, c.PolicyFlag, Categories = c.Components.Select(x => x.CategoryCode).ToList() }
        ).ToListAsync();

        var routing = await db.RoutingRules.ToDictionaryAsync(r => r.Code, r => r.DepartmentCode);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(Oman).Date);

        var claims = submitted
            .Select(s => new
            {
                Day = DateOnly.FromDateTime(s.SubmittedAt.ToOffset(Oman).Date),
                s.Categories,
                // BR-WF-03: each damaged part has a department; a policy flag adds general review
                Departments = s.Categories
                    .Concat(s.PolicyFlag == null ? [] : ["policy_verification_pending"])
                    .Where(routing.ContainsKey)
                    .Select(code => routing[code])
                    .Distinct()
                    .ToList(),
            })
            .Where(c => from == null || c.Day >= from)
            .Where(c => to == null || c.Day <= to)
            .Where(c => department == null || c.Departments.Contains(department))
            .ToList();

        var ages = claims.Select(c => today.DayNumber - c.Day.DayNumber).ToList();

        return Ok(new Metrics(
            claims.Count,
            claims.SelectMany(c => c.Categories).CountBy(x => x).ToDictionary(),
            claims.SelectMany(c => c.Departments).CountBy(x => x).ToDictionary(),
            new Dictionary<string, int>
            {
                ["0-2 days"] = ages.Count(a => a <= 2),
                ["3-7 days"] = ages.Count(a => a is > 2 and <= 7),
                ["8-14 days"] = ages.Count(a => a is > 7 and <= 14),
                ["over 14 days"] = ages.Count(a => a > 14),
            }));
    }
}

// Nothing closes a claim yet, so every submitted claim is still open
public record Metrics(
    int OpenClaims,
    Dictionary<string, int> ByCategory,
    Dictionary<string, int> ByDepartment,
    Dictionary<string, int> ByAge);
