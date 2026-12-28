using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ClaimFlow.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PersonnelController : ControllerBase
{
    private readonly PersonnelService _personnelService;
    private readonly StaffAuthenticationService _authenticationService;
    private readonly IWebHostEnvironment _environment;

    public PersonnelController(
        PersonnelService personnelService,
        StaffAuthenticationService authenticationService,
        IWebHostEnvironment environment)
    {
        _personnelService = personnelService;
        _authenticationService = authenticationService;
        _environment = environment;
    }

    [Authorize(Policy = "StaffAccess")]
    [HttpGet("queue")]
     public async Task<IActionResult> GetQueue(
    [FromServices] IPersonnelRepository repository)
    {
    if (!_environment.IsDevelopment())
    {
        return NotFound();
    }

    var staffIdValue = User.FindFirstValue(
        ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(staffIdValue, out var staffId))
    {
        return Unauthorized();
    }

    var queue = await repository.GetQueueAsync(staffId);

    if (queue == null)
    {
        return Forbid("StaffSession");
    }

    return Ok(queue);
    }

    [HttpPost("login")]
    [EnableRateLimiting("staff-login")]
    public async Task<IActionResult> Login(
        PersonnelLoginRequest request)
    {
        // Enable only in Development until integration is secured.
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var result = await _authenticationService.LoginAsync(
            request);

        if (result == null)
        {
            return Unauthorized(new
            {
                message = "Invalid username or password."
            });
        }

        return Ok(result);
    }
    [Authorize(Policy = "SupervisorAccess")]
[HttpGet("claims/{reference}")]
public async Task<IActionResult> GetClaimDetails(
    string reference,
    [FromServices] PersonnelClaimDetailsRepository repository)
{
    if (!_environment.IsDevelopment())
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
        reference, staffId);

    if (details == null)
    {
        return NotFound();
    }

    return Ok(details);
}
// Perform a real supervisor workflow action.
[Authorize(Policy = "SupervisorAccess")]
[HttpPost("claims/{reference}/transitions")]
[ProducesResponseType(typeof(PersonnelTransitionResponseDto), 200)]
[ProducesResponseType(400)]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
[ProducesResponseType(404)]
[ProducesResponseType(409)]
public async Task<IActionResult> ApplyTransition(
    string reference,
    [FromBody] PersonnelTransitionRequestDto request,
    [FromServices] PersonnelWorkflowService workflowService,
    [FromQuery] Guid? componentId = null,
    [FromHeader(Name = "X-Correlation-ID")]
    Guid? correlationId = null)
{
    // Real personnel endpoints are currently Development-only.
    if (!_environment.IsDevelopment())
    {
        return NotFound();
    }

    // Get the staff identity from the authenticated session.
    var staffIdValue = User.FindFirstValue(
        ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(staffIdValue, out var staffId))
    {
        return Unauthorized();
    }

    try
    {
        var result = await workflowService.ApplyTransitionAsync(
            staffId,
            reference,
            request,
            correlationId ?? Guid.NewGuid(),
            componentId);

        return Ok(result);
    }
    catch (UnauthorizedAccessException)
    {
        return NotFound();
    }
    catch (KeyNotFoundException)
    {
        return NotFound();
    }
    catch (ArgumentException ex)
    {
        return Problem(
            title: ex.Message,
            statusCode: 400);
    }
        catch (WorkflowConflictException ex)
    {
        return Conflict(new
        {
            code = "invalid_transition",
            message = ex.Message
        });
    }
    catch (InvalidOperationException ex)
    {
        return Problem(
            title: ex.Message,
            statusCode: 409);
    }
}
}