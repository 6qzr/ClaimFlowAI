using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/personnel/components")]
[Authorize(
    Policy = "StaffAccess",
    Roles = PersonnelRoles.DepartmentOfficer)]
public class DepartmentDecisionController(
    DepartmentDecisionService service,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost("{componentId:guid}/transitions")]
    public async Task<IActionResult> ApplyDecision(
        Guid componentId,
        PersonnelTransitionRequestDto request,
        [FromHeader(Name = "X-Correlation-ID")]
        Guid? correlationId = null)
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

        // Only approved workflow operations are enabled.
        if (request.Action != "Approve" &&
            request.Action != "Reject" &&
            request.Action != "CloseComponent" &&
            request.Action != "RequestInformation" &&
            request.Action != "InformationReceived")
        {
            return BadRequest(new
            {
                code = "invalid_action",
                message = "Unsupported department action."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 1000)
        {
            return BadRequest(new
            {
                code = "invalid_reason",
                message =
                    "A reason between 1 and 1000 characters is required."
            });
        }

        if (componentId == Guid.Empty ||
            correlationId == Guid.Empty)
        {
            return BadRequest(new
            {
                code = "invalid_id",
                message = "A valid identifier is required."
            });
        }

        try
        {
            var result = await service.ApplyAsync(
              staffId,
             componentId,
             request.Action,
             request.Reason,
              correlationId ?? Guid.NewGuid());

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid("StaffSession");
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (WorkflowConflictException ex)
        {
            return Conflict(new
            {
                code = "invalid_transition",
                message = ex.Message
            });
        }
    }
}