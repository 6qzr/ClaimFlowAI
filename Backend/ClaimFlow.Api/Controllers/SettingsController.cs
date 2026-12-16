using System.Globalization;
using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/settings")]
public class SettingsController(ClaimFlowContext db) : ControllerBase
{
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
            return value.Split(',').All(v => v is "pdf" or "jpeg" or "png");
        }

        if (key == "calendar.working_days")
        {
            return value.Split(',').All(v => v is "sun" or "mon" or "tue" or "wed" or "thu" or "fri" or "sat");
        }

        if (key == "classification.min_confidence")
        {
            return double.TryParse(value, CultureInfo.InvariantCulture, out var number) && number is >= 0 and <= 1;
        }

        // All other settings are whole numbers above zero
        return int.TryParse(value, out var whole) && whole > 0;
    }
}
