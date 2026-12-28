using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/personnel/department")]
[Authorize(
    Policy = "StaffAccess",
    Roles = PersonnelRoles.DepartmentOfficer)]
public class DepartmentPersonnelController(
    DepartmentClaimDetailsRepository repository,
    IWebHostEnvironment environment) : ControllerBase
{
    // Return claim details within the officer's department.
    [HttpGet("claims/{reference}")]
    public async Task<IActionResult> GetClaimDetails(
        string reference)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var staffIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(staffIdValue, out var staffId))
        {
            return Unauthorized();
        }

        var details = await repository.GetClaimDetailsAsync(
            reference,
            staffId);

        if (details == null)
        {
            return NotFound();
        }

        return Ok(details);
    }
}