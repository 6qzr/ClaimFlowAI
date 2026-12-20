using System.Globalization;
using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/settings")]
public class SettingsController : ControllerBase
{
    private readonly ClaimFlowContext db;

    public SettingsController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        return Ok(await db.Settings.OrderBy(s => s.Key).ToListAsync());
    }

    [HttpPut("{key}")]
    public async Task<IActionResult> Update(string key, SettingUpdate update)
    {
        // Only seeded keys exist, so a typo cannot create a new setting
        var setting = await db.Settings.FindAsync(key);
        if (setting == null)
        {
            return NotFound();
        }

        if (!IsValid(key, update.Value))
        {
            return Problem("This value is not allowed for this setting.", statusCode: 400);
        }

        setting.Value = update.Value;
        setting.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Ok(setting);
    }

    public static bool IsValid(string key, string value)
    {
        if (key == "upload.allowed_types")
        {
            string[] types = ["pdf", "jpeg", "png"];
            return value.Split(',').All(v => types.Contains(v));
        }

        if (key == "calendar.working_days")
        {
            string[] days = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];
            return value.Split(',').All(v => days.Contains(v));
        }

        if (key == "classification.min_confidence")
        {
            // InvariantCulture: always read "0.6" with a dot, on any computer
            bool isNumber = double.TryParse(value, CultureInfo.InvariantCulture, out double number);
            return isNumber && number >= 0 && number <= 1;
        }

        // All other settings are whole numbers above zero
        bool isWhole = int.TryParse(value, out int whole);
        return isWhole && whole > 0;
    }
}
