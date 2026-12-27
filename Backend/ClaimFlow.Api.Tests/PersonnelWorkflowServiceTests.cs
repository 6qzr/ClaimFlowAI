using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class PersonnelWorkflowServiceTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly Guid supervisorId = Guid.NewGuid();
    private readonly Guid otherSupervisorId = Guid.NewGuid();
    private readonly Guid seniorId = Guid.NewGuid();
    private readonly Guid administratorId = Guid.NewGuid();

    private readonly Guid claimId = Guid.NewGuid();
    private readonly Guid componentId = Guid.NewGuid();

    private const string Reference = "AMN-2026-000999";

    public PersonnelWorkflowServiceTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();

        db.StaffUsers.AddRange(
            CreateStaff(supervisorId, PersonnelRoles.Supervisor),
            CreateStaff(otherSupervisorId, PersonnelRoles.Supervisor),
            CreateStaff(seniorId, PersonnelRoles.SeniorSupervisor),
            CreateStaff(administratorId, PersonnelRoles.Administrator)
        );

        var now = DateTimeOffset.UtcNow;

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

        db.ClaimComponents.Add(new ClaimComponent
        {
            Id = componentId,
            ClaimId = claimId,
            CategoryCode = "theft",
            Status = ComponentStatus.Confirmed,
            CreatedAt = now
        });

        db.ClaimAssignments.Add(new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            AssignedUserId = supervisorId,
            AssignmentType = AssignmentType.Supervisor,
            Status = AssignmentStatus.Active,
            AssignedAt = now
        });

        db.SaveChanges();
    }

    // Create an isolated test database context.
    private ClaimFlowContext NewContext()
    {
        var options =
            new DbContextOptionsBuilder<ClaimFlowContext>()
                .UseSqlite(connection)
                .UseSnakeCaseNamingConvention()
                .Options;

        return new ClaimFlowContext(options);
    }

    // Create a test staff member.
    private static StaffUser CreateStaff(
        Guid id,
        string role)
    {
        return new StaffUser
        {
            Id = id,
            Username = $"test-{id}",
            DisplayName = "Test Staff",
            Role = role,
            IsActive = true
        };
    }

    // Execute an action using a fresh database context.
    private async Task<PersonnelTransitionResponseDto> Execute(
        string action,
        Guid? staffId = null,
        Guid? selectedComponentId = null,
        string reason = "Test workflow reason")
    {
        using var db = NewContext();

        var service = new PersonnelWorkflowService(
            db,
            TimeProvider.System,
            new EventService(db));

        return await service.ApplyTransitionAsync(
            staffId ?? supervisorId,
            Reference,
            new PersonnelTransitionRequestDto
            {
                Action = action,
                Reason = reason
            },
            Guid.NewGuid(),
            selectedComponentId);
    }

    // Test 1: StartReview persists the status and audit entry.
    [Fact]
    public async Task StartReviewPersistsStatusAndAudit()
    {
        var result = await Execute("StartReview");

        Assert.Equal("SupervisorReview", result.ClaimStatus);

        using var db = NewContext();

        var claim = await db.Claims.FindAsync(claimId);

        Assert.NotNull(claim);
        Assert.Equal(ClaimStatus.SupervisorReview, claim.Status);

        var audit = await db.ClaimAuditEntries.SingleAsync();

        Assert.Equal(supervisorId, audit.ActorStaffId);
        Assert.Equal(ClaimStatus.Received, audit.PreviousClaimStatus);

        Assert.Equal(
            ClaimStatus.SupervisorReview,
            audit.NewClaimStatus);

        Assert.Equal("StartReview", audit.Action);
        Assert.NotEqual(Guid.Empty, audit.CorrelationId);
    }

    // Test 2: Forward uses T5 routing rules.
    [Fact]
    public async Task ForwardCreatesDepartmentAssignment()
    {
        await Execute("StartReview");

        var result = await Execute(
            "Forward",
            selectedComponentId: componentId);

        Assert.Equal(
            "DepartmentalProcessing",
            result.ClaimStatus);

        Assert.Equal("InDepartment", result.ComponentStatus);
        Assert.Equal("special_investigation", result.DepartmentCode);

        using var db = NewContext();

        var assignment = await db.ClaimAssignments
            .SingleAsync(a =>
                a.AssignmentType == AssignmentType.Department);

        Assert.Equal(componentId, assignment.ComponentId);

        Assert.Equal(
            "special_investigation",
            assignment.DepartmentCode);

        var component = await db.ClaimComponents
            .FindAsync(componentId);

        Assert.NotNull(component);
        Assert.Equal(ComponentStatus.InDepartment, component.Status);

        Assert.Equal(2, await db.ClaimAuditEntries.CountAsync());

        Assert.Contains(
            await db.ClaimEvents.ToListAsync(),
            e => e.Type == "component.routed");
    }

    // Test 3: Duplicate forwarding is rejected.
    [Fact]
    public async Task DuplicateForwardIsRejected()
    {
        await Execute("StartReview");

        await Execute(
            "Forward",
            selectedComponentId: componentId);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Execute(
                "Forward",
                selectedComponentId: componentId));

        using var db = NewContext();

        Assert.Equal(
            1,
            await db.ClaimAssignments.CountAsync(a =>
                a.AssignmentType == AssignmentType.Department));

        Assert.Equal(2, await db.ClaimAuditEntries.CountAsync());
    }

    // Test 4: Return saves the status and notification event.
    [Fact]
    public async Task ReturnRequestsAdditionalInformation()
    {
        await Execute("StartReview");

        var result = await Execute("Return");

        Assert.Equal(
            "AwaitingInformation",
            result.ClaimStatus);

        using var db = NewContext();

        var claim = await db.Claims.FindAsync(claimId);

        Assert.NotNull(claim);
        Assert.Equal(ClaimStatus.AwaitingInformation, claim.Status);

        Assert.Contains(
            await db.ClaimEvents.ToListAsync(),
            e => e.Type == "claim.documents_requested");
    }

    // Test 5: Escalate transfers the claim to the senior supervisor.
    [Fact]
    public async Task EscalateCreatesSeniorAssignment()
    {
        var result = await Execute("Escalate");

        Assert.True(result.IsEscalated);
        Assert.Equal("Received", result.ClaimStatus);

        using var db = NewContext();

        var active = await db.ClaimAssignments.SingleAsync(a =>
            a.Status == AssignmentStatus.Active);

        Assert.Equal(seniorId, active.AssignedUserId);

        var previous = await db.ClaimAssignments.SingleAsync(a =>
            a.AssignedUserId == supervisorId);

        Assert.Equal(AssignmentStatus.Cancelled, previous.Status);

        var repository = new PersonnelClaimDetailsRepository(db);

        var oldDetails = await repository.GetClaimDetailsAsync(
            Reference, supervisorId);

        Assert.Null(oldDetails);

        var seniorDetails = await repository.GetClaimDetailsAsync(
            Reference, seniorId);

        Assert.NotNull(seniorDetails);
        Assert.True(seniorDetails.IsEscalated);
    }

    // Test 6: Another supervisor cannot modify the claim.
    [Fact]
    public async Task OtherSupervisorCannotModifyClaim()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Execute("StartReview", otherSupervisorId));

        using var db = NewContext();

        Assert.Empty(await db.ClaimAuditEntries.ToListAsync());
    }

    // Test 7: Administrators cannot perform workflow actions.
    [Fact]
    public async Task AdministratorCannotModifyClaim()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Execute("StartReview", administratorId));
    }

    // Test 8: A reason is required.
    [Fact]
    public async Task MissingReasonIsRejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Execute("StartReview", reason: ""));
    }

    // Test 9: Forward is rejected before review starts.
    [Fact]
    public async Task CannotForwardBeforeReview()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Execute(
                "Forward",
                selectedComponentId: componentId));

        using var db = NewContext();

        Assert.Empty(await db.ClaimAuditEntries.ToListAsync());
        Assert.Empty(await db.ClaimEvents.ToListAsync());
    }

    public void Dispose()
    {
        connection.Dispose();
    }
}