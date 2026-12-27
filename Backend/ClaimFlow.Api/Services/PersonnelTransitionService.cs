using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Services;

public class PersonnelTransitionService
{
    private readonly PersonnelService _personnelService;

    public PersonnelTransitionService(
        PersonnelService personnelService)
    {
        _personnelService = personnelService;
    }

    // Validate and evaluate a supervisor action
    public PersonnelTransitionResponseDto EvaluateTransition(
        PersonnelStaffFixture staff,
        PersonnelClaimDetailsDto claim,
        List<ClaimAssignment> assignments,
        PersonnelTransitionRequestDto request,
        Guid? componentId = null,
        string? departmentCode = null,
        bool isEscalated = false)
    {
        // Only active supervisors can perform these actions
        if (!staff.IsActive ||
            (staff.Role != PersonnelRoles.Supervisor &&
             staff.Role != PersonnelRoles.SeniorSupervisor))
        {
            throw new UnauthorizedAccessException();
        }

        // Check if the staff member can access the claim
        var assignment = _personnelService.GetClaimAssignment(
            claim.ClaimId, staff, assignments);

        if (assignment == null)
        {
            throw new UnauthorizedAccessException();
        }

        // Require a reason for the action
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ArgumentException("Reason is required.");
        }

        // Escalated claims must be handled by a senior supervisor
        if (isEscalated && staff.Role != PersonnelRoles.SeniorSupervisor)
            
        {
            throw new UnauthorizedAccessException();
        }

        // Prepare the transition response
        var result = new PersonnelTransitionResponseDto
        {
            ClaimId = claim.ClaimId,
            ClaimReference = claim.ClaimReference,
            ClaimStatus = claim.Status,
            Action = request.Action,
            IsEscalated = isEscalated
        };

        switch (request.Action)
        {
            // Start reviewing a received claim
            case "StartReview":

                if (claim.Status != "Received")
                {
                    throw new InvalidOperationException(
                        "Only received claims can start review.");
                }

                result.ClaimStatus = "SupervisorReview";
                break;

            // Forward a component to its department
            case "Forward":

                if (claim.Status != "SupervisorReview" &&
                    claim.Status != "DepartmentalProcessing")
                {
                    throw new InvalidOperationException(
                        "The claim must be under review.");
                }

                if (!componentId.HasValue)
                {
                    throw new ArgumentException(
                        "Component ID is required.");
                }

                var component = claim.Components.FirstOrDefault(c =>
                    c.ComponentId == componentId.Value);

                if (component == null)
                {
                    throw new KeyNotFoundException(
                        "Component not found.");
                }

                if (component.Status != "PendingRouting")
                {
                    throw new InvalidOperationException(
                        "Component cannot be forwarded.");
                }

                if (string.IsNullOrWhiteSpace(departmentCode))
                {
                    throw new InvalidOperationException(
                        "No department is available.");
                }

                result.ClaimStatus = "DepartmentalProcessing";
                result.ComponentId = component.ComponentId;
                result.ComponentStatus = "InDepartment";
                result.DepartmentCode = departmentCode;

                break;

            // Return the claim for additional information
            case "Return":

                if (claim.Status != "SupervisorReview")
                {
                    throw new InvalidOperationException(
                        "The claim must be under supervisor review.");
                }

                result.ClaimStatus = "AwaitingInformation";

                break;

            // Escalate the claim to a senior supervisor
            case "Escalate":

                if (claim.Status != "Received" &&
                    claim.Status != "SupervisorReview")
                {
                    throw new InvalidOperationException(
                        "The claim cannot be escalated.");
                }

                if (isEscalated)
                {
                    throw new InvalidOperationException(
                        "The claim is already escalated.");
                }

                // Escalation does not change the claim status
                result.IsEscalated = true;

                break;

            // Reject unsupported actions
            default:
                throw new ArgumentException(
                    "Invalid supervisor action.");
        }

        return result;
    }
}