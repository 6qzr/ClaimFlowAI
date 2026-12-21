using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// The rule: only department officers have a department, and they must have one.
public class StaffUsersControllerTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public StaffUsersControllerTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private async Task<int?> CreateAsync(string role, string? departmentCode)
    {
        var controller = new StaffUsersController(NewContext());
        var request = new StaffUserRequest("user1", "User One", role, departmentCode);
        var result = await controller.Create(request);
        return (result as ObjectResult)?.StatusCode;
    }

    [Fact]
    public async Task Officer_with_a_department_is_created()
    {
        Assert.Equal(201, await CreateAsync("department-officer", "vehicle_assessment"));
    }

    [Fact]
    public async Task Officer_without_a_department_is_refused()
    {
        Assert.Equal(400, await CreateAsync("department-officer", null));
    }

    [Fact]
    public async Task Supervisor_with_a_department_is_refused()
    {
        Assert.Equal(400, await CreateAsync("supervisor", "vehicle_assessment"));
    }

    [Fact]
    public async Task Officer_in_an_inactive_department_is_refused()
    {
        using (var db = NewContext())
        {
            var department = await db.Departments.FindAsync("vehicle_assessment");
            department!.IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.Equal(400, await CreateAsync("department-officer", "vehicle_assessment"));
    }

    [Fact]
    public async Task Database_refuses_a_supervisor_with_a_department()
    {
        using var db = NewContext();
        db.StaffUsers.Add(new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = "bad",
            DisplayName = "Bad",
            Role = "supervisor",
            DepartmentCode = "vehicle_assessment",
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
