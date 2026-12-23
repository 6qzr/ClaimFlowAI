using Microsoft.AspNetCore.Mvc;
using ClaimFlow.Api.Services;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/personnel/demo")]
public class PersonnelDemoController : ControllerBase
{
    private readonly PersonnelService _service;
    private readonly PersonnelDemoRepository _repository;
    private readonly IWebHostEnvironment _environment;

    public PersonnelDemoController(
        PersonnelService service,
        PersonnelDemoRepository repository,
        IWebHostEnvironment environment)
    {
        _service = service;
        _repository = repository;
        _environment = environment;
    }

    // Return the queue for the selected demo scenario
    [HttpGet("queue")]
    public IActionResult GetQueue(string scenario = "supervisor")
    {
        // Allow demo requests only in Development.
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var staff = _repository.GetStaff(scenario);

        // Return a standard error response
        if (staff == null)
        {
            return Problem(
                title: "Invalid demo scenario.",
                statusCode: 400);
        }

        var assignments = _repository.GetAssignments();

        // Filter assignments based on the staff role
        var result = _service.GetQueue(staff, assignments);

        // Convert assignments to queue DTOs
        var queue = result
            .Select(a => _repository.ToQueueDto(a))
            .ToList();

        return Ok(queue);
    }

    // Return details for a selected claim
    [HttpGet("claims/{reference}")]
    public IActionResult GetClaimDetails(
        string reference,
        string scenario = "supervisor")
    {
        // Allow demo requests only in Development
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        // Get the sample staff member
        var staff = _repository.GetStaff(scenario);

        if (staff == null)
        {
            return Problem(
                title: "Invalid demo scenario.",
                statusCode: 400);
        }

        // Get sample assignments
        var assignments = _repository.GetAssignments();

        // Find the claim using its reference
        var claim = assignments.FirstOrDefault(a =>
            _repository.ToQueueDto(a).ClaimReference == reference);

        if (claim == null)
        {
            return NotFound();
        }

        // Check if staff can access the claim
        var assignment = _service.GetClaimAssignment(
            claim.ClaimId, staff, assignments);

        if (assignment == null)
        {
            return NotFound();
        }

        // Get claim details and documents
        var details = _repository.ToClaimDetailsDto(assignment);

        return Ok(details);
    }
        // Perform a supervisor workflow action
    [HttpPost("claims/{reference}/transitions")]
    public IActionResult ApplyTransition(
        string reference,
        [FromBody] PersonnelTransitionRequestDto request,
        [FromServices] PersonnelTransitionService transitionService,
        string scenario = "supervisor",
        Guid? componentId = null)
    {
        // Allow demo requests only in Development
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        // Get the sample staff member
        var staff = _repository.GetStaff(scenario);

        if (staff == null)
        {
            return Problem(
                title: "Invalid demo scenario.",
                statusCode: 400);
        }

        // Allow supervisor roles only
        if (!staff.IsActive ||
            (staff.Role != PersonnelRoles.Supervisor &&
             staff.Role != PersonnelRoles.SeniorSupervisor))
        {
            return Problem(
                title: "Access denied.",
                statusCode: 403);
        }

        try
        {
            // Validate and apply the transition
            var result = _repository.ApplyTransition(
                staff,
                reference,
                request,
                transitionService,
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
        catch (InvalidOperationException ex)
        {
            return Problem(
                title: ex.Message,
                statusCode: 409);
        }
    }
}