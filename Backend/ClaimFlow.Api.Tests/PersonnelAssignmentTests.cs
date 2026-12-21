using ClaimFlow.Api.Models;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Tests;

public class PersonnelAssignmentTests
{
    // Test 1: Assign a new claim to the supervisor
    // with the fewest open claims.
    [Fact]
    public void AssignClaimToAvailableSupervisor()
    {
        // Arrange
        var service = new PersonnelService();

        var supervisorA = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "Supervisor",
            IsActive = true
        };

        var supervisorB = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "Supervisor",
            IsActive = true
        };

        var staff = new List<PersonnelStaffFixture>
        {
            supervisorA,
            supervisorB
        };

        // Supervisor A already has one claim.
        var assignments = new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                ClaimId = Guid.NewGuid(),
                AssignedUserId = supervisorA.Id,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            }
        };

        // Act
        var result = service.AssignClaim(
            Guid.NewGuid(), staff, assignments);

        // Assert: Supervisor B should receive the new claim.
        Assert.NotNull(result);
        Assert.Equal(supervisorB.Id, result.AssignedUserId);
    }

    // Test 2: A supervisor can only see their own claims.
    [Fact]
    public void SupervisorSeesOwnClaims()
    {
        // Arrange
        var service = new PersonnelService();

        var supervisor = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "Supervisor",
            IsActive = true
        };

        var assignments = new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                AssignedUserId = supervisor.Id,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            },
            new ClaimAssignment
            {
                AssignedUserId = Guid.NewGuid(),
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            }
        };

        // Act
        var result = service.GetQueue(supervisor, assignments);

        // Assert: Only the supervisor's own claim is returned.
        Assert.Single(result);
        Assert.Equal(supervisor.Id, result[0].AssignedUserId);
    }

    // Test 3: A senior supervisor can see all supervisor claims.
    [Fact]
    public void SeniorSupervisorSeesAllSupervisorClaims()
    {
        // Arrange
        var service = new PersonnelService();

        var staff = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "SeniorSupervisor",
            IsActive = true
        };

        var assignments = new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            },
            new ClaimAssignment
            {
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            },
            new ClaimAssignment
            {
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active
            }
        };

        // Act
        var result = service.GetQueue(staff, assignments);

        // Assert: Only supervisor assignments are returned.
        Assert.Equal(2, result.Count);
    }

    // Test 4: A department officer can only see
    // assignments from their own department.
    [Fact]
    public void DepartmentOfficerSeesOwnDepartment()
    {
        // Arrange
        var service = new PersonnelService();

        var staff = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "DepartmentOfficer",
            DepartmentCode = "vehicle_assessment",
            IsActive = true
        };

        var assignments = new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                DepartmentCode = "vehicle_assessment",
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active
            },
            new ClaimAssignment
            {
                DepartmentCode = "general_review",
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active
            }
        };

        // Act
        var result = service.GetQueue(staff, assignments);

        // Assert: Only the officer's department is returned.
        Assert.Single(result);
        Assert.Equal("vehicle_assessment",
            result[0].DepartmentCode);
    }

    // Test 5: Make sure the same claim is not assigned twice.
    [Fact]
    public void DuplicateAssignmentIsPrevented()
    {
        // Arrange
        var service = new PersonnelService();

        var claimId = Guid.NewGuid();

        var staff = new List<PersonnelStaffFixture>
        {
            new PersonnelStaffFixture
            {
                Id = Guid.NewGuid(),
                Role = "Supervisor",
                IsActive = true
            }
        };

        var assignments = new List<ClaimAssignment>();

        // Act: Assign the same claim twice.
        var first = service.AssignClaim(
            claimId, staff, assignments);

        var second = service.AssignClaim(
            claimId, staff, assignments);

        // Assert: Only one assignment should exist.
        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Single(assignments);
    }

    // Test 6: Inactive staff cannot access the queue.
    [Fact]
    public void InactiveStaffCannotSeeQueue()
    {
        // Arrange
        var service = new PersonnelService();

        var staff = new PersonnelStaffFixture
        {
            Role = "Supervisor",
            IsActive = false
        };

        var assignments = new List<ClaimAssignment>();

        // Act and Assert: Access should be denied.
        Assert.Throws<UnauthorizedAccessException>(() =>
            service.GetQueue(staff, assignments));
    }

    // Test 7: No assignment is created
    // when no supervisor is available.
    [Fact]
    public void NoAvailableSupervisorReturnsNull()
    {
        // Arrange
        var service = new PersonnelService();

        var staff = new List<PersonnelStaffFixture>();

        var assignments = new List<ClaimAssignment>();

        // Act
        var result = service.AssignClaim(
            Guid.NewGuid(), staff, assignments);

        // Assert: The result is null and the list is empty.
        Assert.Null(result);
        Assert.Empty(assignments);
    }

    // Test 8: Administrators cannot access the personnel queue.
    [Fact]
    public void AdministratorCannotSeeQueue()
    {
        // Arrange
        var service = new PersonnelService();

        var staff = new PersonnelStaffFixture
        {
            Role = "Administrator",
            IsActive = true
        };

        var assignments = new List<ClaimAssignment>();

        // Act and Assert: Access should be denied.
        Assert.Throws<UnauthorizedAccessException>(() =>
            service.GetQueue(staff, assignments));
    }

    // Test 9: If supervisors have the same number of claims,
    // select the supervisor who has waited the longest.
    [Fact]
    public void AssignClaimToLongestWaitingSupervisor()
    {
        // Arrange
        var service = new PersonnelService();

        var supervisorA = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "Supervisor",
            IsActive = true
        };

        var supervisorB = new PersonnelStaffFixture
        {
            Id = Guid.NewGuid(),
            Role = "Supervisor",
            IsActive = true
        };

        var staff = new List<PersonnelStaffFixture>
        {
            supervisorA,
            supervisorB
        };

        // Both supervisors have one open claim.
        // Supervisor A received the last claim three days ago.
        var assignments = new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                AssignedUserId = supervisorA.Id,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active,
                AssignedAt = DateTimeOffset.UtcNow.AddDays(-3)
            },
            new ClaimAssignment
            {
                AssignedUserId = supervisorB.Id,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active,
                AssignedAt = DateTimeOffset.UtcNow.AddDays(-1)
            }
        };

        // Act
        var result = service.AssignClaim(
            Guid.NewGuid(), staff, assignments);

        // Assert: Supervisor A should receive the new claim.
        Assert.NotNull(result);
        Assert.Equal(supervisorA.Id, result.AssignedUserId);
    }
    // Test that the supervisor response matches the queue contract.
    [Fact]
    public void SupervisorQueueReturnsDto()
    {
        var service = new PersonnelService();
        var repository = new PersonnelDemoRepository();

        var staff = repository.GetStaff("supervisor");

        Assert.NotNull(staff);

        var assignments = repository.GetAssignments();

        var result = service.GetQueue(staff, assignments);

        var assignment = Assert.Single(result);

        var dto = repository.ToQueueDto(assignment);

        Assert.Equal("AMN-2026-000123", dto.ClaimReference);
        Assert.Equal("Received", dto.Status);
    }
    // Test that the department response includes component data.
    [Fact]
    public void DepartmentQueueReturnsDto()
    {
        var service = new PersonnelService();
        var repository = new PersonnelDemoRepository();

        var staff = repository.GetStaff("department");

        Assert.NotNull(staff);

        var assignments = repository.GetAssignments();

        var result = service.GetQueue(staff, assignments);

        var assignment = Assert.Single(result);

        var dto = repository.ToQueueDto(assignment);

        Assert.Equal("Own vehicle damage", dto.ComponentName);
        Assert.Equal("InDepartment", dto.Status);
        Assert.Equal("vehicle_assessment", dto.DepartmentCode);
    }
}