using Microsoft.AspNetCore.Mvc;
using ClaimFlow.Api.Services;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PersonnelController : ControllerBase
{
    private readonly PersonnelService _personnelService;

    public PersonnelController(PersonnelService personnelService)
    {
        _personnelService = personnelService;
    }

    [HttpGet("queue")]
    public IActionResult GetQueue()
    {
        if (!_personnelService.IsQueueReady())
        {
            return StatusCode(501, new
            {
                message = "Personnel queue is not ready."
            });
        }

        return StatusCode(501);
    }
    [HttpPost("login")]
    public IActionResult Login()
    {
        return StatusCode(501, new
        {
            message = "Staff authentication is not ready."
        });
    }
}