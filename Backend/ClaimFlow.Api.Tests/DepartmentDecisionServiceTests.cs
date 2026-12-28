using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaimFlow.Api.Tests;

public class DepartmentDecisionServiceTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly Guid officerId = Guid.NewGuid();
    private readonly Guid otherOfficerId = Guid.NewGuid();
    private readonly Guid adminId = Guid.NewGuid();

    private readonly Guid claimId = Guid.NewGuid();
    private readonly Guid componentId = Guid.NewGuid();
    private readonly Guid assignmentId = Guid.NewGuid();

    public DepartmentDecisionServiceTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();

        var now = DateTimeOffset.UtcNow;

        db.StaffUsers.AddRange(
            new StaffUser
            {
                Id = officerId,
                Username = "vehicle-officer",
                DisplayName = "Vehicle Officer",
                Role = PersonnelRoles.DepartmentOfficer,
                DepartmentCode = "vehicle_assessment",
                IsActive = true
            },
            new StaffUser
            {
                Id = otherOfficerId,
                Username = "other-officer",
                DisplayName = "Other Officer",
                Role = PersonnelRoles.DepartmentOfficer,
                DepartmentCode = "third_party_review",
                IsActive = true
            },
            new StaffUser
            {
                Id = adminId,
                Username = "test-admin",
                DisplayName = "Administrator",
                Role = PersonnelRoles.Administrator,
                IsActive = true
            });

        db.Claims.Add(new Claim
        {
            Id = claimId,
            Reference = "AMN-2026-000999",
            ReporterId = "test-customer",
            Status = ClaimStatus.DepartmentalProcessing,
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
            CategoryCode = "own_vehicle_damage",
            Status = ComponentStatus.InDepartment,
            CreatedAt = now
        });

        db.ClaimAssignments.Add(new ClaimAssignment
        {
            Id = assignmentId,
            ClaimId = claimId,
            ComponentId = componentId,
            DepartmentCode = "vehicle_assessment",
            AssignmentType = AssignmentType.Department,
            Status = AssignmentStatus.Active,
            AssignedAt = now
        });

        db.SaveChanges();
    }

    private ClaimFlowContext NewContext()
    {
        var options =
            new DbContextOptionsBuilder<ClaimFlowContext>()
                .UseSqlite(connection)
                .UseSnakeCaseNamingConvention()
                .Options;

        return new ClaimFlowContext(options);
    }

    private async Task<DepartmentDecisionResponseDto> Execute(
        string action,
        Guid? staffId = null,
        string reason = "Test decision reason")
    {
        using var db = NewContext();

        var service = new DepartmentDecisionService(
            db,
            TimeProvider.System,
            new EventService(db));

        return await service.ApplyAsync(
            staffId ?? officerId,
            componentId,
            action,
            reason,
            Guid.NewGuid());
    }

    // Test 1: Approval resolves a single-component claim.
    [Fact]
    public async Task ApproveResolvesClaim()
    {
        var result = await Execute("Approve");

        Assert.Equal("Approved", result.ComponentStatus);
        Assert.Equal("Resolved", result.ClaimStatus);

        using var db = NewContext();

        var decision = await db.ComponentDecisions
            .SingleAsync();

        Assert.Equal(officerId, decision.DecidedBy);
        Assert.Equal(assignmentId, decision.AssignmentId);

        Assert.Equal(
            ComponentStatus.Approved,
            decision.Decision);

        var audit = await db.ClaimAuditEntries.SingleAsync();

        Assert.Equal(officerId, audit.ActorStaffId);
        Assert.Equal("Approve", audit.Action);
        Assert.Equal(ClaimStatus.Resolved, audit.NewClaimStatus);

        Assert.Contains(
            await db.ClaimEvents.ToListAsync(),
            e => e.Type == "claim.status_changed");
    }

    // Test 2: A claim remains open if another component is unresolved.
    [Fact]
    public async Task ClaimRemainsOpenWithUnresolvedComponents()
    {
        using (var db = NewContext())
        {
            db.ClaimComponents.Add(new ClaimComponent
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                CategoryCode = "third_party_damage",
                Status = ComponentStatus.Confirmed,
                CreatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync();
        }

        var result = await Execute("Approve");

        Assert.Equal("Approved", result.ComponentStatus);

        Assert.Equal(
            "DepartmentalProcessing",
            result.ClaimStatus);
    }

    // Test 3: Duplicate decisions are rejected.
    [Fact]
    public async Task DuplicateApprovalIsRejected()
    {
        await Execute("Approve");

        await Assert.ThrowsAsync<WorkflowConflictException>(
            () => Execute("Approve"));

        using var db = NewContext();

        Assert.Equal(
            1, await db.ComponentDecisions.CountAsync());

        Assert.Equal(
            1, await db.ClaimAuditEntries.CountAsync());
    }

    // Test 4: Another department cannot approve the component.
    [Fact]
    public async Task OtherDepartmentCannotApprove()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => Execute("Approve", otherOfficerId));

        using var db = NewContext();

        Assert.Empty(await db.ComponentDecisions.ToListAsync());
        Assert.Empty(await db.ClaimAuditEntries.ToListAsync());
    }

    // Test 5: Administrators cannot make department decisions.
    [Fact]
    public async Task AdministratorCannotApprove()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Execute("Approve", adminId));
    }

    // Test 6: Close an approved component.
    [Fact]
    public async Task CloseApprovedComponent()
    {
        await Execute("Approve");

        var result = await Execute("CloseComponent");

        Assert.Equal("Closed", result.ComponentStatus);
        Assert.Equal("Resolved", result.ClaimStatus);

        using var db = NewContext();

        var assignment = await db.ClaimAssignments
            .FindAsync(assignmentId);

        Assert.NotNull(assignment);

        Assert.Equal(
            AssignmentStatus.Completed,
            assignment.Status);

        Assert.NotNull(assignment.CompletedAt);

        var decision = await db.ComponentDecisions.SingleAsync();

        Assert.Equal(
            ComponentStatus.Approved,
            decision.Decision);

        Assert.Equal(
            2, await db.ClaimAuditEntries.CountAsync());
    }

    // Test 7: Components cannot close before a decision.
    [Fact]
    public async Task CannotCloseUndecidedComponent()
    {
        await Assert.ThrowsAsync<WorkflowConflictException>(
            () => Execute("CloseComponent"));
    }

   // Test 8: Information requests persist with a deadline.
[Fact]
public async Task RequestInformationPersistsRequest()
{
    var result = await Execute("RequestInformation");

    Assert.Equal(
        "AwaitingInformation",
        result.ComponentStatus);

    Assert.Equal(
        "DepartmentalProcessing",
        result.ClaimStatus);

    using var db = NewContext();

    var request = await db.InformationRequests
        .SingleAsync();

    Assert.Equal(officerId, request.RequestedBy);

    Assert.Equal(
        InformationRequestStatus.Pending,
        request.Status);

    Assert.Equal(
        ComponentStatus.InDepartment,
        request.PreviousStatus);

    Assert.Equal(
        ClaimStatus.DepartmentalProcessing,
        request.PreviousClaimStatus);

    Assert.Equal(
        TimeSpan.FromDays(14),
        request.DueAt - request.RequestedAt);

    Assert.Contains(
        await db.ClaimEvents.ToListAsync(),
        e => e.Type == "claim.documents_requested");

    Assert.DoesNotContain(
        await db.ClaimEvents.ToListAsync(),
        e => e.Type == "claim.status_changed");
}

    // Test 9: Duplicate information requests are rejected.
    [Fact]
    public async Task DuplicateInformationRequestIsRejected()
    {
        await Execute("RequestInformation");

        await Assert.ThrowsAsync<WorkflowConflictException>(
            () => Execute("RequestInformation"));

        using var db = NewContext();

        Assert.Equal(
            1, await db.InformationRequests.CountAsync());

        Assert.Equal(
            1, await db.ClaimAuditEntries.CountAsync());
    }

    // Test 10: A valid reason is required.
    [Fact]
    public async Task MissingReasonIsRejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Execute("Approve", reason: ""));
    }
    private const string TestPassword = "DecisionTest123!";

private WebApplicationFactory<Program> CreateApiFactory()
{
    return new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");

            builder.UseSetting("ProvisionStaff", "false");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ClaimFlowContext>();

                services.AddScoped<ClaimFlowContext>(
                    _ => NewContext());
            });
        });
}

private async Task SignInAsync(
    HttpClient client,
    Guid staffId)
{
    using var db = NewContext();

    var staff = await db.StaffUsers.FindAsync(staffId);

    Assert.NotNull(staff);

    var credential = new StaffCredential
    {
        StaffUserId = staff.Id,
        PasswordHash = ""
    };

    var hasher = new PasswordHasher<StaffCredential>();

    credential.PasswordHash =
        hasher.HashPassword(credential, TestPassword);

    db.StaffCredentials.Add(credential);

    await db.SaveChangesAsync();

    var response = await client.PostAsJsonAsync(
        "/api/personnel/login",
        new
        {
            username = staff.Username,
            password = TestPassword
        });

    response.EnsureSuccessStatusCode();

    using var json = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    var token = json.RootElement
        .GetProperty("token")
        .GetString();

    Assert.False(string.IsNullOrWhiteSpace(token));

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);
}

private Task<HttpResponseMessage> SendApprovalAsync(
    HttpClient client)
{
    return client.PostAsJsonAsync(
        $"/api/personnel/components/{componentId}/transitions",
        new
        {
            action = "Approve",
            reason = "HTTP integration test"
        });
}
// Test 11: Authentication is required.
[Fact]
public async Task DecisionApiRequiresAuthentication()
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    var response = await SendApprovalAsync(client);

    Assert.Equal(
        HttpStatusCode.Unauthorized,
        response.StatusCode);
}

// Test 12: Administrators cannot approve.
[Fact]
public async Task DecisionApiRejectsAdministrator()
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    await SignInAsync(client, adminId);

    var response = await SendApprovalAsync(client);

    Assert.Equal(
        HttpStatusCode.Forbidden,
        response.StatusCode);
}

// Test 13: Other departments cannot access the component.
[Fact]
public async Task DecisionApiRejectsOtherDepartments()
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    await SignInAsync(client, otherOfficerId);

    var response = await SendApprovalAsync(client);

    Assert.Equal(
        HttpStatusCode.NotFound,
        response.StatusCode);
}

// Test 14: Allow authorized approval and reject duplicates.
[Fact]
public async Task DecisionApiApprovesAndRejectsDuplicate()
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    await SignInAsync(client, officerId);

    var first = await SendApprovalAsync(client);

    Assert.Equal(
        HttpStatusCode.OK,
        first.StatusCode);

    var duplicate = await SendApprovalAsync(client);

    Assert.Equal(
        HttpStatusCode.Conflict,
        duplicate.StatusCode);

    using var db = NewContext();

    Assert.Equal(
        1, await db.ComponentDecisions.CountAsync());

    Assert.Equal(
        1, await db.ClaimAuditEntries.CountAsync());
}
// Test 15: Reject an assigned component.
[Fact]
public async Task RejectComponentPersistsDecision()
{
    var result = await Execute("Reject");

    Assert.Equal("Rejected", result.ComponentStatus);
    Assert.Equal("Resolved", result.ClaimStatus);

    using var db = NewContext();

    var decision = await db.ComponentDecisions.SingleAsync();

    Assert.Equal(ComponentStatus.Rejected, decision.Decision);

    Assert.Equal(officerId, decision.DecidedBy);

    var audit = await db.ClaimAuditEntries.SingleAsync();

    Assert.Equal("Reject", audit.Action);

    Assert.Equal(
        ComponentStatus.Rejected,
        audit.NewComponentStatus);
}

// Test 16: A rejected component can be closed.
[Fact]
public async Task CloseRejectedComponent()
{
    await Execute("Reject");

    var result = await Execute("CloseComponent");

    Assert.Equal("Closed", result.ComponentStatus);
    Assert.Equal("Resolved", result.ClaimStatus);

    using var db = NewContext();

    var decision = await db.ComponentDecisions.SingleAsync();

    // The original decision must not be overwritten.
    Assert.Equal(
        ComponentStatus.Rejected,
        decision.Decision);
}

// Create a supervisor assigned to the test claim.
private async Task<Guid> CreateAssignedSupervisor()
{
    using var db = NewContext();

    var supervisorId = Guid.NewGuid();

    db.StaffUsers.Add(new StaffUser
    {
        Id = supervisorId,
        Username = $"test-supervisor-{supervisorId}",
        DisplayName = "Test Supervisor",
        Role = PersonnelRoles.Supervisor,
        IsActive = true
    });

    db.ClaimAssignments.Add(new ClaimAssignment
    {
        Id = Guid.NewGuid(),
        ClaimId = claimId,
        AssignedUserId = supervisorId,
        AssignmentType = AssignmentType.Supervisor,
        Status = AssignmentStatus.Active,
        AssignedAt = DateTimeOffset.UtcNow
    });

    await db.SaveChangesAsync();

    return supervisorId;
}

// Test 17: Close the master claim after component closure.
[Fact]
public async Task CloseMasterClaimPersistsAuditAndEvent()
{
    var supervisorId = await CreateAssignedSupervisor();

    await Execute("Approve");
    await Execute("CloseComponent");

    using var db = NewContext();

    var service = new PersonnelWorkflowService(
        db,
        TimeProvider.System,
        new EventService(db));

    var result = await service.ApplyTransitionAsync(
        supervisorId,
        "AMN-2026-000999",
        new PersonnelTransitionRequestDto
        {
            Action = "CloseClaim",
            Reason = "All departments completed their work"
        },
        Guid.NewGuid());

    Assert.Equal("Closed", result.ClaimStatus);

    var audit = await db.ClaimAuditEntries
        .SingleAsync(a => a.Action == "CloseClaim");

    Assert.Equal(supervisorId, audit.ActorStaffId);

    Assert.Equal(
        ClaimStatus.Resolved,
        audit.PreviousClaimStatus);

    Assert.Equal(
        ClaimStatus.Closed,
        audit.NewClaimStatus);

    var assignment = await db.ClaimAssignments.SingleAsync(a =>
        a.AssignmentType == AssignmentType.Supervisor);

    Assert.Equal(
        AssignmentStatus.Completed,
        assignment.Status);

    Assert.Contains(
        await db.ClaimEvents.ToListAsync(),
        e => e.Type == "claim.closed");
}

// Test 18: A master claim cannot close while a component is open.
[Fact]
public async Task CannotCloseClaimBeforeComponentClosure()
{
    var supervisorId = await CreateAssignedSupervisor();

    await Execute("Approve");

    using var db = NewContext();

    var service = new PersonnelWorkflowService(
        db,
        TimeProvider.System,
        new EventService(db));

    await Assert.ThrowsAsync<WorkflowConflictException>(
        () => service.ApplyTransitionAsync(
            supervisorId,
            "AMN-2026-000999",
            new PersonnelTransitionRequestDto
            {
                Action = "CloseClaim",
                Reason = "Attempt to close too early"
            },
            Guid.NewGuid()));

    var claim = await db.Claims.FindAsync(claimId);

    Assert.NotNull(claim);

    Assert.Equal(ClaimStatus.Resolved, claim.Status);

    Assert.False(await db.ClaimAuditEntries.AnyAsync(a =>
        a.Action == "CloseClaim"));
}
    public void Dispose()
    {
        connection.Dispose();
    }
    [Fact]
public async Task DecisionApiAllowsRejection()
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    await SignInAsync(client, officerId);

    var response = await client.PostAsJsonAsync(
        $"/api/personnel/components/{componentId}/transitions",
        new
        {
            action = "Reject",
            reason = "Component assessment rejected"
        });

    Assert.Equal(
        HttpStatusCode.OK,
        response.StatusCode);

    using var db = NewContext();

    var decision = await db.ComponentDecisions.SingleAsync();

    Assert.Equal(
        ComponentStatus.Rejected,
        decision.Decision);
}
// Test 20: Other departments can continue processing.
[Fact]
public async Task InformationRequestDoesNotBlockOtherDepartments()
{
    var secondComponentId = Guid.NewGuid();

    using (var db = NewContext())
    {
        db.ClaimComponents.Add(new ClaimComponent
        {
            Id = secondComponentId,
            ClaimId = claimId,
            CategoryCode = "third_party_damage",
            Status = ComponentStatus.InDepartment,
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.ClaimAssignments.Add(new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            ComponentId = secondComponentId,
            DepartmentCode = "third_party_review",
            AssignmentType = AssignmentType.Department,
            Status = AssignmentStatus.Active,
            AssignedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync();
    }

    // First department requests information.
    var firstResult = await Execute("RequestInformation");

    Assert.Equal(
        "AwaitingInformation",
        firstResult.ComponentStatus);

    Assert.Equal(
        "DepartmentalProcessing",
        firstResult.ClaimStatus);

    // Second department can still reject its component.
    using (var db = NewContext())
    {
        var service = new DepartmentDecisionService(
            db,
            TimeProvider.System,
            new EventService(db));

        var secondResult = await service.ApplyAsync(
            otherOfficerId,
            secondComponentId,
            "Reject",
            "Third-party assessment rejected",
            Guid.NewGuid());

        Assert.Equal(
            "Rejected",
            secondResult.ComponentStatus);

        Assert.Equal(
            "DepartmentalProcessing",
            secondResult.ClaimStatus);
    }

    // The first department receives the information.
    var resumed = await Execute("InformationReceived");

    Assert.Equal(
        "InDepartment",
        resumed.ComponentStatus);

    // The first department can now approve.
    var approved = await Execute("Approve");

    Assert.Equal("Approved", approved.ComponentStatus);
    Assert.Equal("Resolved", approved.ClaimStatus);
}

// Test 21: Receiving information resumes processing.
[Fact]
public async Task InformationReceivedResumesComponent()
{
    await Execute("RequestInformation");

    var result = await Execute("InformationReceived");

    Assert.Equal(
        "InDepartment",
        result.ComponentStatus);

    Assert.Equal(
        "DepartmentalProcessing",
        result.ClaimStatus);

    using var db = NewContext();

    var request = await db.InformationRequests.SingleAsync();

    Assert.Equal(
        InformationRequestStatus.Responded,
        request.Status);

    Assert.NotNull(request.RespondedAt);

    var audit = await db.ClaimAuditEntries.SingleAsync(a =>
        a.Action == "InformationReceived");

    Assert.Equal(officerId, audit.ActorStaffId);

    Assert.Equal(
        ComponentStatus.AwaitingInformation,
        audit.PreviousComponentStatus);

    Assert.Equal(
        ComponentStatus.InDepartment,
        audit.NewComponentStatus);
}

// Test 22: Prevent receiving information twice.
[Fact]
public async Task DuplicateInformationReceivedIsRejected()
{
    await Execute("RequestInformation");

    await Execute("InformationReceived");

    await Assert.ThrowsAsync<WorkflowConflictException>(
        () => Execute("InformationReceived"));

    using var db = NewContext();

    Assert.Equal(
        1,
        await db.InformationRequests.CountAsync());

    Assert.Equal(
        2,
        await db.ClaimAuditEntries.CountAsync());
}

// Test 23: Another department cannot resume a component.
[Fact]
public async Task OtherDepartmentCannotReceiveInformation()
{
    await Execute("RequestInformation");

    await Assert.ThrowsAsync<KeyNotFoundException>(
        () => Execute(
            "InformationReceived",
            otherOfficerId));

    using var db = NewContext();

    var request = await db.InformationRequests.SingleAsync();

    Assert.Equal(
        InformationRequestStatus.Pending,
        request.Status);
}

// Test 24: InformationReceived is supported by the real API.
[Fact]
public async Task DecisionApiAllowsInformationReceived()
{
    await Execute("RequestInformation");

    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    await SignInAsync(client, officerId);

    var response = await client.PostAsJsonAsync(
        $"/api/personnel/components/{componentId}/transitions",
        new
        {
            action = "InformationReceived",
            reason = "Requested documents received"
        });

    Assert.Equal(
        HttpStatusCode.OK,
        response.StatusCode);

    using var db = NewContext();

    var request = await db.InformationRequests.SingleAsync();

    Assert.Equal(
        InformationRequestStatus.Responded,
        request.Status);

    var component =
        await db.ClaimComponents.FindAsync(componentId);

    Assert.NotNull(component);

    Assert.Equal(
        ComponentStatus.InDepartment,
        component.Status);
}
}