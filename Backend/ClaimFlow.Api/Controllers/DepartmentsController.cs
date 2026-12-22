using System.Text.RegularExpressions;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/departments")]
public class DepartmentsController : ControllerBase
{
    private readonly ClaimFlowContext db;

    public DepartmentsController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        return Ok(await db.Departments.OrderBy(d => d.Name).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(DepartmentRequest request)
    {
        if (!IsValidCode(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            return Problem("A code like vehicle_assessment and a name are required.", statusCode: 400);
        }

        if (await db.Departments.AnyAsync(d => d.Code == request.Code))
        {
            return Problem("This code is already used.", statusCode: 409);
        }

        var department = new Department { Code = request.Code, Name = request.Name, IsActive = request.IsActive };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        return Created("/api/admin/departments/" + department.Code, department);
    }

    // The code in the address says which department to change. The code itself never changes.
    [HttpPut("{code}")]
    public async Task<IActionResult> Update(string code, DepartmentRequest request)
    {
        var department = await db.Departments.FindAsync(code);
        if (department == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Problem("A name is required.", statusCode: 400);
        }

        department.Name = request.Name;
        department.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return Ok(department);
    }

    public static bool IsValidCode(string code)
    {
        return Regex.IsMatch(code ?? "", "^[a-z][a-z_]*$");
    }
}
