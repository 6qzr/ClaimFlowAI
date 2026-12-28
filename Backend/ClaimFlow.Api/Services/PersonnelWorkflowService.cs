using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public class PersonnelWorkflowService(
    ClaimFlowContext db,
    TimeProvider clock,
    EventService events)
{
    public async Task<PersonnelTransitionResponseDto>
        ApplyTransitionAsync(
            Guid staffId,
            string reference,
            PersonnelTransitionRequestDto request,
            Guid correlationId,
            Guid? componentId = null)
    {
        // Validate the reason.
        if (string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 1000)
        {
            throw new ArgumentException(
                "A reason between 1 and 1000 characters is required.");
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Correlation ID is required.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        // Serialize workflow changes for the same claim in PostgreSQL.
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM claims WHERE reference = {reference} FOR UPDATE");
        }

        // Find an active supervisor.
        var staff = await db.StaffUsers
            .SingleOrDefaultAsync(s =>
                s.Id == staffId && s.IsActive);

        if (staff == null ||
            (staff.Role != PersonnelRoles.Supervisor &&
             staff.Role != PersonnelRoles.SeniorSupervisor))
        {
            throw new UnauthorizedAccessException();
        }

        // Find a submitted claim.
        var claim = await db.Claims
            .Include(c => c.Components)
            .SingleOrDefaultAsync(c =>
                c.Reference == reference &&
                c.Status != ClaimStatus.Draft &&
                db.ClaimSubmissions.Any(s =>
                    s.ClaimId == c.Id));

        if (claim == null)
        {
            throw new KeyNotFoundException(
                "Claim not found.");
        }

        // Check the supervisor assignment.
        var assignment = await db.ClaimAssignments
            .SingleOrDefaultAsync(a =>
                a.ClaimId == claim.Id &&
                a.AssignmentType == AssignmentType.Supervisor &&
                (a.Status == AssignmentStatus.Active ||
                 a.Status == AssignmentStatus.Pending));

        if (assignment == null ||
            (staff.Role == PersonnelRoles.Supervisor &&
             assignment.AssignedUserId != staffId))
        {
            throw new UnauthorizedAccessException();
        }

        // Check whether the claim is assigned to a senior supervisor.
        bool isEscalated = await db.StaffUsers
            .AnyAsync(s =>
                s.Id == assignment.AssignedUserId &&
                s.Role == PersonnelRoles.SeniorSupervisor);

        var previousClaimStatus = claim.Status;

        ClaimComponent? component = null;
        ComponentStatus? previousComponentStatus = null;
        string? departmentCode = null;

        var now = clock.GetUtcNow();

        switch (request.Action)
        {
            // Start reviewing a received claim.
            case "StartReview":

                if (componentId.HasValue)
                {
                    throw new ArgumentException(
                        "StartReview is a claim-level action.");
                }

                if (claim.Status != ClaimStatus.Received)
                {
                    throw new InvalidOperationException(
                        "Only received claims can start review.");
                }

                claim.Status = ClaimStatus.SupervisorReview;

                break;

            // Forward a component to its configured department.
            case "Forward":

                if (claim.Status != ClaimStatus.SupervisorReview &&
                    claim.Status != ClaimStatus.DepartmentalProcessing)
                {
                    throw new InvalidOperationException(
                        "The claim must be under review.");
                }

                if (!componentId.HasValue)
                {
                    throw new ArgumentException(
                        "Component ID is required.");
                }

                component = claim.Components
                    .SingleOrDefault(c =>
                        c.Id == componentId.Value);

                if (component == null)
                {
                    throw new KeyNotFoundException(
                        "Component not found.");
                }

                if (component.Status != ComponentStatus.Confirmed)
                {
                    throw new InvalidOperationException(
                        "Component cannot be forwarded.");
                }

                // Read the routing rule configured by T5.
                departmentCode = await (
                    from rule in db.RoutingRules
                    join department in db.Departments
                        on rule.DepartmentCode equals department.Code
                    where rule.Code == component.CategoryCode &&
                          department.IsActive
                    select department.Code
                ).SingleOrDefaultAsync();

                if (departmentCode == null)
                {
                    throw new InvalidOperationException(
                        "No active department is available.");
                }

                // Prevent duplicate department assignments.
                bool alreadyAssigned = await db.ClaimAssignments
                    .AnyAsync(a =>
                        a.ComponentId == component.Id &&
                        a.AssignmentType == AssignmentType.Department &&
                        (a.Status == AssignmentStatus.Active ||
                         a.Status == AssignmentStatus.Pending));

                if (alreadyAssigned)
                {
                    throw new InvalidOperationException(
                        "Component is already assigned.");
                }

                previousComponentStatus = component.Status;

                component.Status = ComponentStatus.InDepartment;

                claim.Status = ClaimStatus.DepartmentalProcessing;

                // Create a real department assignment.
                db.ClaimAssignments.Add(new ClaimAssignment
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.Id,
                    ComponentId = component.Id,
                    DepartmentCode = departmentCode,
                    AssignmentType = AssignmentType.Department,
                    Status = AssignmentStatus.Active,
                    AssignedAt = now
                });

                break;

            // Return the claim for additional information.
            case "Return":

                if (componentId.HasValue)
                {
                    throw new ArgumentException(
                        "Return is a claim-level action.");
                }

                if (claim.Status != ClaimStatus.SupervisorReview)
                {
                    throw new InvalidOperationException(
                        "The claim must be under supervisor review.");
                }

                claim.Status = ClaimStatus.AwaitingInformation;

                break;

            // Escalate the claim to an active senior supervisor.
            case "Escalate":

                if (componentId.HasValue)
                {
                    throw new ArgumentException(
                        "Escalate is a claim-level action.");
                }

                if (claim.Status != ClaimStatus.Received &&
                    claim.Status != ClaimStatus.SupervisorReview)
                {
                    throw new InvalidOperationException(
                        "The claim cannot be escalated.");
                }

                if (isEscalated)
                {
                    throw new InvalidOperationException(
                        "The claim is already escalated.");
                }

                var senior = await db.StaffUsers
                    .Where(s =>
                        s.IsActive &&
                        s.Role == PersonnelRoles.SeniorSupervisor)
                    .OrderBy(s => s.Id)
                    .FirstOrDefaultAsync();

                if (senior == null)
                {
                    throw new InvalidOperationException(
                        "No active senior supervisor is available.");
                }

                // End the previous assignment.
                assignment.Status = AssignmentStatus.Cancelled;
                assignment.CompletedAt = now;

                await db.SaveChangesAsync();

                // Create a new senior supervisor assignment.
                db.ClaimAssignments.Add(new ClaimAssignment
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.Id,
                    AssignedUserId = senior.Id,
                    AssignmentType = AssignmentType.Supervisor,
                    Status = AssignmentStatus.Active,
                    AssignedAt = now
                });

                // Escalation does not change the claim status.
                isEscalated = true;

                break;

                        // Close a fully resolved claim.
            case "CloseClaim":

                if (componentId.HasValue)
                {
                    throw new ArgumentException(
                        "CloseClaim is a claim-level action.");
                }

                // Only the assigned supervisor or senior supervisor
                // can close the master claim.
                if (assignment.AssignedUserId != staffId)
                {
                    throw new UnauthorizedAccessException();
                }

                if (claim.Status != ClaimStatus.Resolved)
                {
                    throw new WorkflowConflictException(
                        "Only resolved claims can be closed.");
                }

                // All components must be closed first.
                if (claim.Components.Count == 0 ||
                    claim.Components.Any(c =>
                        c.Status != ComponentStatus.Closed))
                {
                    throw new WorkflowConflictException(
                        "All claim components must be closed first.");
                }

                bool openDepartmentAssignments =
                    await db.ClaimAssignments.AnyAsync(a =>
                        a.ClaimId == claim.Id &&
                        a.AssignmentType ==
                            AssignmentType.Department &&
                        (a.Status == AssignmentStatus.Active ||
                         a.Status == AssignmentStatus.Pending));

                if (openDepartmentAssignments)
                {
                    throw new WorkflowConflictException(
                        "Department assignments are still open.");
                }

                // Do not close claims with pending information requests.
                bool pendingInformation = await (
                    from information in db.InformationRequests

                    join departmentAssignment in db.ClaimAssignments
                        on information.AssignmentId
                        equals departmentAssignment.Id

                    where departmentAssignment.ClaimId == claim.Id &&
                          information.Status ==
                              InformationRequestStatus.Pending

                    select information.Id

                ).AnyAsync();

                if (pendingInformation)
                {
                    throw new WorkflowConflictException(
                        "Pending information requests must be resolved first.");
                }

                claim.Status = ClaimStatus.Closed;

                assignment.Status = AssignmentStatus.Completed;

                assignment.CompletedAt = now;

                break;

            // Reject unsupported actions.
            default:

                throw new ArgumentException(
                    "Invalid workflow action.");
        }

        claim.LastActivityAt = now;

        // Record the workflow transition.
        db.ClaimAuditEntries.Add(new ClaimAuditEntry
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            ComponentId = component?.Id,
            ActorStaffId = staff.Id,
            ActorRole = staff.Role,
            Action = request.Action,
            PreviousClaimStatus = previousClaimStatus,
            NewClaimStatus = claim.Status,
            PreviousComponentStatus = previousComponentStatus,
            NewComponentStatus = component?.Status,
            Reason = request.Reason.Trim(),
            CorrelationId = correlationId,
            CreatedAt = now
        });

        await db.SaveChangesAsync();

        // Publish the department routing event.
        if (request.Action == "Forward")
        {
            await PublishEventAsync(
                "component.routed", claim.Id);
        }

        // Notify the customer that additional documents are needed.
        if (request.Action == "Return")
        {
            await PublishEventAsync(
                "claim.documents_requested", claim.Id);
        }
                // Publish the claim closure event.
        if (request.Action == "CloseClaim")
        {
            await PublishEventAsync(
                "claim.closed",
                claim.Id);
        }

        // Notify the customer when the claim status changes.
        if (previousClaimStatus != claim.Status)
        {
            await PublishEventAsync(
                "claim.status_changed", claim.Id);
        }

        // Save status, assignment, audit and events together.
        await transaction.CommitAsync();

        return new PersonnelTransitionResponseDto
        {
            ClaimId = claim.Id,
            ClaimReference = claim.Reference!,
            Action = request.Action,
            ClaimStatus = claim.Status.ToString(),
            ComponentId = component?.Id,
            ComponentStatus = component?.Status.ToString(),
            DepartmentCode = departmentCode,
            IsEscalated = isEscalated
        };
    }

    // Record workflow events using T5's event service.
    private async Task PublishEventAsync(
        string eventType,
        Guid claimId)
    {
        var result = await events.ReceiveAsync(
            new EventRequest(
                Guid.NewGuid(),
                eventType,
                claimId));

        if (result != EventResult.Saved)
        {
            throw new InvalidOperationException(
                "Unable to record the workflow event.");
        }
    }
}