using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class StaffAuthenticationServiceTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly TimeProvider clock = TimeProvider.System;

    private readonly IPasswordHasher<StaffCredential> hasher = new PasswordHasher<StaffCredential>();
       

    private const string Password = "TestPassword123!";

    public StaffAuthenticationServiceTests()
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

    private async Task<Guid> CreateStaff(
        bool isActive = true,
        bool hasCredential = true)
    {
        using var db = NewContext();

        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = "test-supervisor",
            DisplayName = "Test Supervisor",
            Role = PersonnelRoles.Supervisor,
            IsActive = isActive
        };

        db.StaffUsers.Add(staff);

        if (hasCredential)
        {
            var credential = new StaffCredential
            {
                StaffUserId = staff.Id,
                PasswordHash = string.Empty
            };

            credential.PasswordHash =
                hasher.HashPassword(credential, Password);

            db.StaffCredentials.Add(credential);
        }

        await db.SaveChangesAsync();

        return staff.Id;
    }

    private static PersonnelLoginRequest CreateRequest(
        string password = Password)
    {
        return new PersonnelLoginRequest
        {
            Username = "test-supervisor",
            Password = password
        };
    }

    // Test 1: Valid credentials return a session token.
    [Fact]
    public async Task LoginWithValidCredentials()
    {
        var staffId = await CreateStaff();

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            CreateRequest());

        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
        Assert.Equal(staffId, result.StaffId);
        Assert.Equal(PersonnelRoles.Supervisor, result.Role);

        var session = await db.StaffSessions.SingleAsync();

        Assert.Equal(staffId, session.StaffUserId);
        Assert.NotEqual(result.Token, session.TokenHash);
    }

    // Test 2: Reject an incorrect password.
    [Fact]
    public async Task RejectInvalidPassword()
    {
        await CreateStaff();

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            CreateRequest("WrongPassword"));

        Assert.Null(result);
        Assert.Empty(await db.StaffSessions.ToListAsync());
    }

    // Test 3: Reject inactive staff.
    [Fact]
    public async Task RejectInactiveStaff()
    {
        await CreateStaff(isActive: false);

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            CreateRequest());

        Assert.Null(result);
        Assert.Empty(await db.StaffSessions.ToListAsync());
    }

    // Test 4: Reject unknown users.
    [Fact]
    public async Task RejectUnknownUser()
    {
        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            CreateRequest());

        Assert.Null(result);
    }

    // Test 5: Reject users without credentials.
    [Fact]
    public async Task RejectStaffWithoutCredentials()
    {
        await CreateStaff(hasCredential: false);

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            CreateRequest());

        Assert.Null(result);
    }

    // Test 6: Retrieve staff using a valid session token.
    [Fact]
    public async Task GetStaffFromValidToken()
    {
        var staffId = await CreateStaff();

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var login = await service.LoginAsync(
            CreateRequest());

        Assert.NotNull(login);

        var staff = await service.GetStaffAsync(login.Token);

        Assert.NotNull(staff);
        Assert.Equal(staffId, staff.Id);
    }

    // Test 7: Reject an invalid session token.
    [Fact]
    public async Task RejectInvalidToken()
    {
        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.GetStaffAsync(
            new string('A', 64));

        Assert.Null(result);
    }

    // Test 8: Reject an expired session.
    [Fact]
    public async Task RejectExpiredSession()
    {
        await CreateStaff();

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var login = await service.LoginAsync(
            CreateRequest());

        Assert.NotNull(login);

        var session = await db.StaffSessions.SingleAsync();

        session.ExpiresAt = clock.GetUtcNow().AddMinutes(-1);

        await db.SaveChangesAsync();

        var staff = await service.GetStaffAsync(login.Token);

        Assert.Null(staff);
    }

    // Test 9: Reject sessions of deactivated staff.
    [Fact]
    public async Task RejectSessionAfterDeactivation()
    {
        var staffId = await CreateStaff();

        using var db = NewContext();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var login = await service.LoginAsync(
            CreateRequest());

        Assert.NotNull(login);

        var staff = await db.StaffUsers.FindAsync(staffId);

        Assert.NotNull(staff);

        staff.IsActive = false;

        await db.SaveChangesAsync();

        var result = await service.GetStaffAsync(login.Token);

        Assert.Null(result);
    }
    // Test 10: An administrator can sign in with valid credentials.
    [Fact]
    public async Task AdministratorCanLogin()
    {
        using var db = NewContext();

        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = "test-admin",
            DisplayName = "Test Administrator",
            Role = PersonnelRoles.Administrator,
            IsActive = true
        };

        var credential = new StaffCredential
        {
            StaffUserId = staff.Id,
            PasswordHash = string.Empty
        };

        credential.PasswordHash =
            hasher.HashPassword(credential, Password);

        db.StaffUsers.Add(staff);
        db.StaffCredentials.Add(credential);

        await db.SaveChangesAsync();

        var service = new StaffAuthenticationService(
            db, clock, hasher);

        var result = await service.LoginAsync(
            new PersonnelLoginRequest
            {
                Username = "test-admin",
                Password = Password
            });

        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
        Assert.Equal(staff.Id, result.StaffId);
        Assert.Equal(PersonnelRoles.Administrator, result.Role);

        var authenticatedStaff =
            await service.GetStaffAsync(result.Token);

        Assert.NotNull(authenticatedStaff);
        Assert.Equal(
            PersonnelRoles.Administrator,
            authenticatedStaff.Role);
    }

    public void Dispose()
    {
        connection.Dispose();
    }
}