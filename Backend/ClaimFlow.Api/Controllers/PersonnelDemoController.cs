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

    // Show synthetic assignments for a selected demo scenario
    [HttpGet("queue")]
    public IActionResult GetQueue(string scenario = "supervisor")
    {
        // The demo is only available in Development
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var staff = _repository.GetStaff(scenario);

        if (staff == null)
        {
            return BadRequest("Invalid demo scenario.");
        }

        var assignments = _repository.GetAssignments();

        var result = _service.GetQueue(staff, assignments);

        return Ok(result);
    }
}