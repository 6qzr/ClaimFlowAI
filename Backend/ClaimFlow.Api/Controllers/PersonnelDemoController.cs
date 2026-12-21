using Microsoft.AspNetCore.Mvc;
using ClaimFlow.Api.Services;
using ClaimFlow.Api.Repositories;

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
            return Problem(title: "Invalid demo scenario.",statusCode: 400);
        }

        var assignments = _repository.GetAssignments();

        // Filter assignments based on the staff role
        var result = _service.GetQueue(staff, assignments);

        // Convert assignments to queue DTOs
        var queue = result.Select(a => _repository.ToQueueDto(a)).ToList();

        return Ok(queue);
    }
}