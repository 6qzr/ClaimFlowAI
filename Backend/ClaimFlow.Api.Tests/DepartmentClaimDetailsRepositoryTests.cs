using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class DepartmentClaimDetailsRepositoryTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly Guid claimId = Guid.NewGuid();
    private readonly Guid vehicleComponentId = Guid.NewGuid();
    private readonly Guid thirdPartyComponentId = Guid.NewGuid();
    private readonly Guid vehicleOfficerId = Guid.NewGuid();
    private readonly Guid thirdPartyOfficerId = Guid.NewGuid();

    private const string Reference = "AMN-2026-000001";

    public DepartmentClaimDetailsRepositoryTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();

        var now = DateTimeOffset.UtcNow;

        db.StaffUsers.AddRange(
            new StaffUser
            {
                Id = vehicleOfficerId,
                Username = "vehicle-officer",
                DisplayName = "Vehicle Officer",
                Role = PersonnelRoles.DepartmentOfficer,
                DepartmentCode = "vehicle_assessment",
                IsActive = true
            },
            new StaffUser
            {
                Id = thirdPartyOfficerId,
                Username = "third-party-officer",
                DisplayName = "Third Party Officer",
                Role = PersonnelRoles.DepartmentOfficer,
                DepartmentCode = "third_party_review",
                IsActive = true
            });

        db.Claims.Add(new Claim
        {
            Id = claimId,
            Reference = Reference,
            ReporterId = "test-customer",
            Status = ClaimStatus.Received,
            CreatedAt = now,
            LastActivityAt = now
        });

        db.ClaimSubmissions.Add(new ClaimSubmission
        {
            ClaimId = claimId,
            SubmittedBy = "test-customer",
            SubmittedAt = now
        });

        db.ClaimComponents.AddRange(
            new ClaimComponent
            {
                Id = vehicleComponentId,
                ClaimId = claimId,
                CategoryCode = "own_vehicle_damage",
                Status = ComponentStatus.Confirmed,
                CreatedAt = now
            },
            new ClaimComponent
            {
                Id = thirdPartyComponentId,
                ClaimId = claimId,
                CategoryCode = "third_party_damage",
                Status = ComponentStatus.Confirmed,
                CreatedAt = now
            });

        db.ClaimAssignments.AddRange(
            new ClaimAssignment
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                ComponentId = vehicleComponentId,
                DepartmentCode = "vehicle_assessment",
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active,
                AssignedAt = now
            },
            new ClaimAssignment
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                ComponentId = thirdPartyComponentId,
                DepartmentCode = "third_party_review",
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active,
                AssignedAt = now
            });

        db.ClaimDocuments.Add(new ClaimDocument
        {
            ClaimId = claimId,
            DocumentTypeCode = "police_report",
            CurrentVersion = 1,
            Status = DocumentStatus.AcceptedForIntake
        });

        db.SaveChanges();
    }

    private ClaimFlowContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ClaimFlowContext(options);
    }

    // Test 1: Vehicle officer sees only vehicle components.
    [Fact]
    public async Task VehicleOfficerSeesOwnDepartmentComponent()
    {
        using var db = NewContext();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, vehicleOfficerId);

        Assert.NotNull(result);

        var component = Assert.Single(result.Components);

        Assert.Equal(vehicleComponentId, component.ComponentId);
        Assert.Equal("Own vehicle damage", component.Name);

        // Claim-wide evidence is not exposed to department officers.
        Assert.Empty(result.Documents);
    }

    // Test 2: Third-party officer sees only their component.
    [Fact]
    public async Task ThirdPartyOfficerSeesOwnDepartmentComponent()
    {
        using var db = NewContext();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, thirdPartyOfficerId);

        Assert.NotNull(result);

        var component = Assert.Single(result.Components);

        Assert.Equal(thirdPartyComponentId, component.ComponentId);
    }

    // Test 3: Unknown staff cannot access claim details.
    [Fact]
    public async Task UnknownStaffCannotAccessClaim()
    {
        using var db = NewContext();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, Guid.NewGuid());

        Assert.Null(result);
    }

    // Test 4: Inactive staff cannot access claim details.
    [Fact]
    public async Task InactiveStaffCannotAccessClaim()
    {
        using var db = NewContext();

        var staff = await db.StaffUsers.FindAsync(vehicleOfficerId);

        Assert.NotNull(staff);

        staff.IsActive = false;

        await db.SaveChangesAsync();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, vehicleOfficerId);

        Assert.Null(result);
    }

    // Test 5: Completed assignments are excluded.
    [Fact]
    public async Task CompletedAssignmentIsExcluded()
    {
        using var db = NewContext();

        var assignment = await db.ClaimAssignments
            .SingleAsync(a =>
                a.ComponentId == vehicleComponentId);

        assignment.Status = AssignmentStatus.Completed;
        assignment.CompletedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, vehicleOfficerId);

        Assert.Null(result);
    }

    // Test 6: Inactive departments cannot access claims.
    [Fact]
    public async Task InactiveDepartmentCannotAccessClaim()
    {
        using var db = NewContext();

        var department = await db.Departments
            .FindAsync("vehicle_assessment");

        Assert.NotNull(department);

        department.IsActive = false;

        await db.SaveChangesAsync();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, vehicleOfficerId);

        Assert.Null(result);
    }

    // Test 7: Unsubmitted claims cannot be accessed.
    [Fact]
    public async Task UnsubmittedClaimCannotBeAccessed()
    {
        using var db = NewContext();

        var submission = await db.ClaimSubmissions
            .SingleAsync(s => s.ClaimId == claimId);

        db.ClaimSubmissions.Remove(submission);

        await db.SaveChangesAsync();

        var repository = new DepartmentClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            Reference, vehicleOfficerId);

        Assert.Null(result);
    }

    public void Dispose()
    {
        connection.Dispose();
    }
}