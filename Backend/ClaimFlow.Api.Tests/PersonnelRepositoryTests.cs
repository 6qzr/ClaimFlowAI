using ClaimFlow.Api.Models;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class PersonnelRepositoryTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly Guid staffId = Guid.NewGuid();

    public PersonnelRepositoryTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();

        // Add a test supervisor
        var staff = new StaffUser
        {
            Id = staffId,
            Username = "test-supervisor",
            DisplayName = "Test Supervisor",
            Role = "supervisor",
            IsActive = true
        };

        db.StaffUsers.Add(staff);

        db.SaveChanges();
    }

    // Create a test database context
    private ClaimFlowContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ClaimFlowContext(options);
    }

    // Close the database connection after each test
    public void Dispose()
    {
        connection.Dispose();
    }

    // Create a sample claim for testing
    private async Task<Guid> CreateClaim()
    {
        using var db = NewContext();

        var claim = new Claim
        {
            Id = Guid.NewGuid(),
            ReporterId = "test-customer",
            Status = ClaimStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
            LastActivityAt = DateTimeOffset.UtcNow
        };

        db.Claims.Add(claim);

        await db.SaveChangesAsync();

        return claim.Id;
    }

    // Create a sample supervisor assignment
    private ClaimAssignment CreateAssignment(Guid claimId)
    {
        return new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            AssignedUserId = staffId,
            AssignmentType = AssignmentType.Supervisor,
            Status = AssignmentStatus.Active,
            AssignedAt = DateTimeOffset.UtcNow
        };
    }

    // Test 1: Save and read an assignment
    [Fact]
    public async Task SaveAndGetAssignment()
    {
        var claimId = await CreateClaim();

        var assignment = CreateAssignment(claimId);

        using (var db = NewContext())
        {
            var repository = new PersonnelRepository(db);

            repository.Add(assignment);

            await repository.SaveChangesAsync();
        }

        using (var db = NewContext())
        {
            var repository = new PersonnelRepository(db);

            var result = await repository.GetByIdAsync(
                assignment.Id);

            Assert.NotNull(result);

            Assert.Equal(claimId, result.ClaimId);

            Assert.Equal(assignment.AssignedUserId,
                result.AssignedUserId);

            Assert.Equal(AssignmentStatus.Active, result.Status);
        }
    }

    // Test 2: Return assignments for one claim only
    [Fact]
    public async Task GetAssignmentsForClaim()
    {
        var claimA = await CreateClaim();
        var claimB = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        repository.Add(CreateAssignment(claimA));
        repository.Add(CreateAssignment(claimB));

        await repository.SaveChangesAsync();

        var result = await repository.GetForClaimAsync(claimA);

        Assert.Single(result);
        Assert.Equal(claimA, result[0].ClaimId);
    }

    // Test 3: Prevent duplicate supervisor assignments
    [Fact]
    public async Task DatabasePreventsDuplicateAssignment()
    {
        var claimId = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        repository.Add(CreateAssignment(claimId));

        await repository.SaveChangesAsync();

        repository.Add(CreateAssignment(claimId));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.SaveChangesAsync());
    }

    // Test 4: Allow a new assignment after completion
    [Fact]
    public async Task NewAssignmentAfterCompletion()
    {
        var claimId = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        var firstAssignment = CreateAssignment(claimId);

        firstAssignment.Status = AssignmentStatus.Completed;
        firstAssignment.CompletedAt = DateTimeOffset.UtcNow;

        repository.Add(firstAssignment);

        await repository.SaveChangesAsync();

        repository.Add(CreateAssignment(claimId));

        await repository.SaveChangesAsync();

        var result = await repository.GetForClaimAsync(claimId);

        Assert.Equal(2, result.Count);
    }

    // Test 5: Prevent duplicate department assignments
    [Fact]
    public async Task DatabasePreventsDuplicateDepartmentAssignment()
    {
        var claimId = await CreateClaim();
        var componentId = Guid.NewGuid();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        var first = CreateAssignment(claimId);

        first.AssignedUserId = null;
        first.ComponentId = componentId;
        first.AssignmentType = AssignmentType.Department;
        first.DepartmentCode = "vehicle_assessment";

        repository.Add(first);

        await repository.SaveChangesAsync();

        var second = CreateAssignment(claimId);

        second.AssignedUserId = null;
        second.ComponentId = componentId;
        second.AssignmentType = AssignmentType.Department;
        second.DepartmentCode = "vehicle_assessment";

        repository.Add(second);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.SaveChangesAsync());
    }

    // Test 6: Department assignment requires a component
    [Fact]
    public async Task DepartmentAssignmentRequiresComponent()
    {
        var claimId = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        var assignment = CreateAssignment(claimId);

        assignment.AssignedUserId = null;
        assignment.AssignmentType = AssignmentType.Department;
        assignment.DepartmentCode = "vehicle_assessment";
        assignment.ComponentId = null;

        repository.Add(assignment);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.SaveChangesAsync());
    }

    // Test 7: Prevent assignment to a staff user that does not exist
    [Fact]
    public async Task AssignmentRequiresExistingStaffUser()
    {
        var claimId = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        var assignment = CreateAssignment(claimId);

        assignment.AssignedUserId = Guid.NewGuid();

        repository.Add(assignment);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.SaveChangesAsync());
    }

    // Test 8: Prevent assignment to a department that does not exist
    [Fact]
    public async Task AssignmentRequiresExistingDepartment()
    {
        var claimId = await CreateClaim();

        using var db = NewContext();

        var repository = new PersonnelRepository(db);

        var assignment = CreateAssignment(claimId);

        assignment.AssignedUserId = null;
        assignment.ComponentId = Guid.NewGuid();
        assignment.AssignmentType = AssignmentType.Department;
        assignment.DepartmentCode = "unknown_department";

        repository.Add(assignment);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.SaveChangesAsync());
    }
}