using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using ClaimFlow.Api.Repositories;
using Microsoft.AspNetCore.Http;

namespace ClaimFlow.Api.Tests;

public class PersonnelTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    public PersonnelTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();
    }

    private ClaimFlowContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ClaimFlowContext(options);
    }

    private PersonnelController CreateController(
    ClaimFlowContext db,
    string environment = "Development")
    {
        var authenticationService =
            new StaffAuthenticationService(
                db,
                TimeProvider.System,
                new PasswordHasher<StaffCredential>());

        return new PersonnelController(
            new PersonnelService(),
            authenticationService,
            new TestEnvironment
            {
                EnvironmentName = environment
            });
    }

    [Fact]
    public void QueueIsNotReady()
    {
        var service = new PersonnelService();

        var result = service.IsQueueReady();

        Assert.False(result);
    }

    [Fact]
    public async Task GetQueueReturns401WithoutStaffIdentity()
   {
    using var db = NewContext();

    var controller = CreateController(db);

    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext()
    };

    var repository = new PersonnelRepository(db);

    var result = await controller.GetQueue(repository);

    Assert.IsType<UnauthorizedResult>(result);
   }

    [Fact]
    public async Task LoginReturns401ForInvalidCredentials()
    {
        using var db = NewContext();

        var controller = CreateController(db);

        var request = new PersonnelLoginRequest
        {
            Username = "unknown-user",
            Password = "WrongPassword"
        };

        var result = await controller.Login(request);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task LoginReturns200ForValidCredentials()
    {
        using var db = NewContext();

        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = "test-supervisor",
            DisplayName = "Test Supervisor",
            Role = PersonnelRoles.Supervisor,
            IsActive = true
        };

        var credential = new StaffCredential
        {
            StaffUserId = staff.Id,
            PasswordHash = string.Empty
        };

        var hasher = new PasswordHasher<StaffCredential>();

        credential.PasswordHash = hasher.HashPassword(
            credential,
            "TestPassword123!");

        db.StaffUsers.Add(staff);
        db.StaffCredentials.Add(credential);

        await db.SaveChangesAsync();

        var controller = CreateController(db);

        var result = await controller.Login(
            new PersonnelLoginRequest
            {
                Username = staff.Username,
                Password = "TestPassword123!"
            });

        var response = Assert.IsType<OkObjectResult>(result);

        var login = Assert.IsType<PersonnelLoginResponse>(
            response.Value);

        Assert.Equal(staff.Id, login.StaffId);
        Assert.Equal(PersonnelRoles.Supervisor, login.Role);
        Assert.NotEmpty(login.Token);
    }

    [Fact]
    public async Task LoginReturns404OutsideDevelopment()
    {
        using var db = NewContext();

        var controller = CreateController(
            db, Environments.Production);

        var result = await controller.Login(
            new PersonnelLoginRequest
            {
                Username = "test-supervisor",
                Password = "TestPassword123!"
            });

        Assert.IsType<NotFoundResult>(result);
    }

    public void Dispose()
    {
        connection.Dispose();
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } =Environments.Development;
            

        public string ApplicationName { get; set; } ="ClaimFlow.Api";
            

        public string ContentRootPath { get; set; } =string.Empty;
            

        public string WebRootPath { get; set; } =string.Empty;
            

        public IFileProvider ContentRootFileProvider { get; set; } =new NullFileProvider();
            

        public IFileProvider WebRootFileProvider { get; set; } =new NullFileProvider();
            
    }
}