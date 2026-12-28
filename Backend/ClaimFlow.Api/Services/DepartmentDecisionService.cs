using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public class DepartmentDecisionService(
    ClaimFlowContext db,
    TimeProvider clock,
    EventService events)
{
    public async Task<DepartmentDecisionResponseDto>
    ApplyAsync(
        Guid staffId,
        Guid componentId,
        string action,
        string reason,
        Guid correlationId)
    {
        // Validate the request.
        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Trim().Length > 1000)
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

        // Validate the authenticated department officer.
        var staff = await db.StaffUsers
            .SingleOrDefaultAsync(s =>
                s.Id == staffId &&
                s.IsActive &&
                s.Role == PersonnelRoles.DepartmentOfficer);

        if (staff == null ||
            string.IsNullOrWhiteSpace(staff.DepartmentCode))
        {
            throw new UnauthorizedAccessException();
        }

        // Check that the department is active.
        bool activeDepartment = await db.Departments
            .AnyAsync(d =>
                d.Code == staff.DepartmentCode &&
                d.IsActive);

        if (!activeDepartment)
        {
            throw new UnauthorizedAccessException();
        }

        // Locate the submitted claim within department scope.
        var claimId = await (
            from assignment in db.ClaimAssignments

            join component in db.ClaimComponents
                on assignment.ComponentId equals
                    (Guid?)component.Id

            join claim in db.Claims
                on assignment.ClaimId equals claim.Id

            where component.Id == componentId
                && component.ClaimId == claim.Id
                && assignment.AssignmentType ==
                    AssignmentType.Department
                && assignment.DepartmentCode ==
                    staff.DepartmentCode
                && assignment.Status ==
                    AssignmentStatus.Active
                && claim.Reference != null
                && claim.Status != ClaimStatus.Draft
                && db.ClaimSubmissions.Any(s =>
                    s.ClaimId == claim.Id)

            select (Guid?)claim.Id

        ).SingleOrDefaultAsync();

        if (!claimId.HasValue)
        {
            throw new KeyNotFoundException(
                "Component not found.");
        }

        // Serialize concurrent changes to the same claim.
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM claims WHERE id = {claimId.Value} FOR UPDATE");
        }

        var claimRecord = await db.Claims
            .Include(c => c.Components)
            .SingleAsync(c => c.Id == claimId.Value);

        // Recheck the assignment after acquiring the lock.
        var assignmentRecord = await db.ClaimAssignments
            .SingleOrDefaultAsync(a =>
                a.ClaimId == claimRecord.Id &&
                a.ComponentId == componentId &&
                a.DepartmentCode == staff.DepartmentCode &&
                a.AssignmentType == AssignmentType.Department &&
                a.Status == AssignmentStatus.Active);

        if (assignmentRecord == null)
        {
            throw new KeyNotFoundException(
                "Component not found.");
        }

        var componentRecord = claimRecord.Components
            .SingleOrDefault(c => c.Id == componentId);

        if (componentRecord == null)
        {
            throw new KeyNotFoundException(
                "Component not found.");
        }

               var now = clock.GetUtcNow();

        var previousClaimStatus = claimRecord.Status;

        var previousComponentStatus =
            componentRecord.Status;

        var existingDecision = await db.ComponentDecisions
            .SingleOrDefaultAsync(d =>
                d.ComponentId == componentId);

        switch (action)
        {
            // Approve a component under department review.
            case "Approve":
            case "Reject":

                if (existingDecision != null)
                {
                    throw new WorkflowConflictException(
                        "The component already has a final decision.");
                }

                if (claimRecord.Status !=
                        ClaimStatus.DepartmentalProcessing ||
                    componentRecord.Status !=
                        ComponentStatus.InDepartment)
                {
                    throw new WorkflowConflictException("The component cannot be decided in its current state.");
                        
                }

                var decisionStatus = action == "Approve"
                ? ComponentStatus.Approved
                : ComponentStatus.Rejected;

                componentRecord.Status = decisionStatus;

                db.ComponentDecisions.Add(
                    new ComponentDecision
                    {
                        Id = Guid.NewGuid(),
                        ComponentId = componentRecord.Id,
                        AssignmentId = assignmentRecord.Id,
                        DecidedBy = staff.Id,
                        Decision = decisionStatus,
                        Reason = reason.Trim(),
                        DecidedAt = now
                    });

                break;

            // Close a component with an existing final decision.
            case "CloseComponent":

                if (claimRecord.Status !=
                        ClaimStatus.DepartmentalProcessing &&
                    claimRecord.Status !=
                        ClaimStatus.Resolved)
                {
                    throw new WorkflowConflictException(
                         "The component cannot be decided in its current state.");
                }

                if (componentRecord.Status !=
                        ComponentStatus.Approved &&
                    componentRecord.Status !=
                        ComponentStatus.Rejected)
                {
                    throw new WorkflowConflictException(
                        "Only approved or rejected components can be closed.");
                }

                if (existingDecision == null ||
                    existingDecision.Decision != componentRecord.Status)
                {
                    throw new WorkflowConflictException(
                        "A final component decision is required.");
                }

                componentRecord.Status =
                    ComponentStatus.Closed;

                // Complete the department assignment.
                assignmentRecord.Status =
                    AssignmentStatus.Completed;

                assignmentRecord.CompletedAt = now;

                break;

                        // Request additional customer information.
            case "RequestInformation":

                if (claimRecord.Status !=
                        ClaimStatus.DepartmentalProcessing ||
                    componentRecord.Status !=
                        ComponentStatus.InDepartment)
                {
                    throw new WorkflowConflictException(
                        "Information cannot be requested in the current state.");
                }

                if (existingDecision != null)
                {
                    throw new WorkflowConflictException(
                        "The component already has a final decision.");
                }

                bool pendingRequest =
                    await db.InformationRequests.AnyAsync(r =>
                        r.AssignmentId == assignmentRecord.Id &&
                        r.Status ==
                            InformationRequestStatus.Pending);

                if (pendingRequest)
                {
                    throw new WorkflowConflictException(
                        "An information request is already pending.");
                }

                // Read the deadline configured by T5.
                var configuredDays = await db.Settings
                    .Where(s =>
                        s.Key == "info_request.max_days")
                    .Select(s => s.Value)
                    .SingleOrDefaultAsync();

                if (!int.TryParse(configuredDays, out var maxDays) ||
                    maxDays <= 0)
                {
                    throw new InvalidOperationException(
                        "Invalid information request configuration.");
                }

                db.InformationRequests.Add(
                    new InformationRequest
                    {
                        Id = Guid.NewGuid(),
                        AssignmentId = assignmentRecord.Id,
                        RequestedBy = staff.Id,
                        Description = reason.Trim(),
                        PreviousStatus = componentRecord.Status,
                        PreviousClaimStatus = claimRecord.Status,
                        Status = InformationRequestStatus.Pending,
                        RequestedAt = now,
                        DueAt = now.AddDays(maxDays)
                    });

                 // Only pause the affected component.
                // Other departments can continue processing the claim.
                componentRecord.Status =ComponentStatus.AwaitingInformation;
    

                break;
                // Confirm that the requested information was received.
case "InformationReceived":

    if (componentRecord.Status !=
            ComponentStatus.AwaitingInformation ||
        (
            claimRecord.Status !=
                ClaimStatus.DepartmentalProcessing &&
            claimRecord.Status !=
                ClaimStatus.AwaitingInformation
        ))
    {
        throw new WorkflowConflictException(
            "The component is not awaiting information.");
    }

    var pendingInformationRequest =
        await db.InformationRequests
            .SingleOrDefaultAsync(r =>
                r.AssignmentId == assignmentRecord.Id &&
                r.Status == InformationRequestStatus.Pending);

    if (pendingInformationRequest == null)
    {
        throw new WorkflowConflictException(
            "No pending information request exists.");
    }

    if (pendingInformationRequest.PreviousStatus !=
            ComponentStatus.InDepartment ||
        pendingInformationRequest.PreviousClaimStatus !=
            ClaimStatus.DepartmentalProcessing)
    {
        throw new WorkflowConflictException(
            "The previous workflow state is invalid.");
    }

    pendingInformationRequest.Status = InformationRequestStatus.Responded;

       
    pendingInformationRequest.RespondedAt = now;

    componentRecord.Status =ComponentStatus.InDepartment;

        
    // Restore claims paused under the previous behaviour.
    claimRecord.Status =  ClaimStatus.DepartmentalProcessing;
      

    break;

            default:

                throw new ArgumentException(
                    "Unsupported department action.");
        }

        // Resolve the master claim only when all components
        // have reached a resolved state.
        bool allResolved =
            claimRecord.Components.All(c =>
                c.Status == ComponentStatus.Approved ||
                c.Status == ComponentStatus.Rejected ||
                c.Status == ComponentStatus.Closed);

        if (claimRecord.Status ==
                ClaimStatus.DepartmentalProcessing &&
            allResolved)
        {
            claimRecord.Status = ClaimStatus.Resolved;
        }
        claimRecord.LastActivityAt = now;

        // Record both component and master claim status changes.
        db.ClaimAuditEntries.Add(new ClaimAuditEntry
        {
            Id = Guid.NewGuid(),
            ClaimId = claimRecord.Id,
            ComponentId = componentRecord.Id,
            ActorStaffId = staff.Id,
            ActorRole = staff.Role,
            Action = action,
            PreviousClaimStatus = previousClaimStatus,
            NewClaimStatus = claimRecord.Status,
            PreviousComponentStatus =
                previousComponentStatus,
            NewComponentStatus = componentRecord.Status,
            Reason = reason.Trim(),
            CorrelationId = correlationId,
            CreatedAt = now
        });

        await db.SaveChangesAsync();

                // Notify the customer that information is required.
        if (action == "RequestInformation")
        {
            var result = await events.ReceiveAsync(
                new EventRequest(
                    Guid.NewGuid(),
                    "claim.documents_requested",
                    claimRecord.Id));

            if (result != EventResult.Saved)
            {
                throw new InvalidOperationException(
                    "Unable to record the information request event.");
            }
        }

        // Notify the customer if the master status has changed.
        if (previousClaimStatus != claimRecord.Status)
        {
            var result = await events.ReceiveAsync(
                new EventRequest(
                    Guid.NewGuid(),
                    "claim.status_changed",
                    claimRecord.Id));

            if (result != EventResult.Saved)
            {
                throw new InvalidOperationException(
                    "Unable to record the workflow event.");
            }
        }

        await transaction.CommitAsync();

        return new DepartmentDecisionResponseDto
        {
            ClaimId = claimRecord.Id,
            ComponentId = componentRecord.Id,
            ClaimReference = claimRecord.Reference!,
            ClaimStatus = claimRecord.Status.ToString(),
            ComponentStatus =
                componentRecord.Status.ToString(),
            DepartmentCode = staff.DepartmentCode!,
            Action = action
        };
    }
}