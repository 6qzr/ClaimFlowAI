using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may call this. There is no sign-in yet.
[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "AdministratorAccess")]
public class StaffUsersController : ControllerBase
{
    private static readonly string[] Roles =
        ["supervisor", "senior-supervisor", "department-officer", "administrator", "management-viewer"];

    private readonly ClaimFlowContext db;

    public StaffUsersController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        return Ok(await db.StaffUsers.OrderBy(u => u.Username).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(StaffUserRequest request)
    {
        string? error = await Check(request);
        if (error != null)
        {
            return Problem(error, statusCode: 400);
        }

        if (await db.StaffUsers.AnyAsync(u => u.Username == request.Username))
        {
            return Problem("This username is already used.", statusCode: 409);
        }

        var user = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            DisplayName = request.DisplayName,
            Role = request.Role,
            DepartmentCode = request.DepartmentCode,
            IsActive = request.IsActive,
        };
        db.StaffUsers.Add(user);
        await db.SaveChangesAsync();
        return Created("/api/admin/users/" + user.Id, user);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, StaffUserRequest request)
    {
        var user = await db.StaffUsers.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        string? error = await Check(request);
        if (error != null)
        {
            return Problem(error, statusCode: 400);
        }

        bool nameTaken = await db.StaffUsers.AnyAsync(u => u.Username == request.Username && u.Id != id);
        if (nameTaken)
        {
            return Problem("This username is already used.", statusCode: 409);
        }

        user.Username = request.Username;
        user.DisplayName = request.DisplayName;
        user.Role = request.Role;
        user.DepartmentCode = request.DepartmentCode;
        user.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return Ok(user);
    }

    // Returns a message when the request is wrong, or null when it is fine
    private async Task<string?> Check(StaffUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return "A username and a display name are required.";
        }

        if (!Roles.Contains(request.Role))
        {
            return "Unknown role.";
        }

        // Only department officers belong to a department, and they must have one
        bool isOfficer = request.Role == "department-officer";
        if (isOfficer != (request.DepartmentCode != null))
        {
            return "Only department officers have a department, and they must have one.";
        }

        if (request.DepartmentCode != null)
        {
            var department = await db.Departments.FindAsync(request.DepartmentCode);
            if (department == null)
            {
                return "This department does not exist.";
            }

            if (!department.IsActive)
            {
                return "This department is not active.";
            }
        }

        return null;
    }
}
