using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;

namespace ClaimFlow.Api.Repositories;

public class PersonnelDemoRepository
{
    private readonly Guid supervisorA =
        Guid.Parse("11111111-1111-4111-8111-111111111111");

    private readonly Guid supervisorB =
        Guid.Parse("22222222-2222-4222-8222-222222222222");

    private readonly Guid seniorSupervisor =
        Guid.Parse("99999999-9999-4999-8999-999999999999");

    private readonly PersonnelDemoWorkflowState state = new();

    private readonly List<ClaimAssignment> initialAssignments;

    public PersonnelDemoRepository()
    {
        initialAssignments = CreateAssignments();
    }

    // Return a sample staff member for the demo
    public PersonnelStaffFixture? GetStaff(string scenario)
    {
        if (scenario == "supervisor")
        {
            return new PersonnelStaffFixture
            {
                Id = supervisorA,
                Name = "Supervisor A",
                Role = PersonnelRoles.Supervisor,
                IsActive = true
            };
        }

        if (scenario == "senior")
        {
            return new PersonnelStaffFixture
            {
                Id = seniorSupervisor,
                Name = "Senior Supervisor",
                Role = PersonnelRoles.SeniorSupervisor,
                IsActive = true
            };
        }

        if (scenario == "department")
        {
            return new PersonnelStaffFixture
            {
                Name = "Department Officer",
                Role = PersonnelRoles.DepartmentOfficer,
                DepartmentCode = "vehicle_assessment",
                IsActive = true
            };
        }

        return null;
    }

    // Create the initial sample assignments
    private List<ClaimAssignment> CreateAssignments()
    {
        return new List<ClaimAssignment>
        {
            new ClaimAssignment
            {
                Id = Guid.NewGuid(),
                ClaimId = Guid.Parse(
                    "33333333-3333-4333-8333-333333333333"),
                AssignedUserId = supervisorA,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            },

            new ClaimAssignment
            {
                Id = Guid.NewGuid(),
                ClaimId = Guid.Parse(
                    "44444444-4444-4444-8444-444444444444"),
                AssignedUserId = supervisorB,
                AssignmentType = AssignmentType.Supervisor,
                Status = AssignmentStatus.Active
            },

            new ClaimAssignment
            {
                Id = Guid.NewGuid(),
                ClaimId = Guid.Parse(
                    "55555555-5555-4555-8555-555555555555"),
                ComponentId = Guid.Parse(
                    "66666666-6666-4666-8666-666666666666"),
                DepartmentCode = "vehicle_assessment",
                AssignmentType = AssignmentType.Department,
                Status = AssignmentStatus.Active
            }
        };
    }

    // Return current assignments, including forwarded components
    public List<ClaimAssignment> GetAssignments()
    {
        lock (state.SyncRoot)
        {
            return initialAssignments
                .Concat(state.DepartmentAssignments)
                .Select(a => new ClaimAssignment
                {
                    Id = a.Id,
                    ClaimId = a.ClaimId,
                    ComponentId = a.ComponentId,

                    AssignedUserId =
                        a.AssignmentType == AssignmentType.Supervisor &&
                        state.EscalatedClaims.Contains(a.ClaimId)
                            ? seniorSupervisor
                            : a.AssignedUserId,

                    DepartmentCode = a.DepartmentCode,
                    AssignmentType = a.AssignmentType,
                    Status = a.Status,
                    AssignedAt = a.AssignedAt,
                    CompletedAt = a.CompletedAt
                })
                .ToList();
        }
    }

    // Convert a demo assignment into queue response data
    public PersonnelQueueDto ToQueueDto(ClaimAssignment assignment)
    {
        lock (state.SyncRoot)
        {
            var reference = assignment.ClaimId.ToString() switch
            {
                "33333333-3333-4333-8333-333333333333"
                    => "AMN-2026-000123",

                "44444444-4444-4444-8444-444444444444"
                    => "AMN-2026-000124",

                "55555555-5555-4555-8555-555555555555"
                    => "AMN-2026-000125",

                _ => throw new InvalidOperationException(
                    "Unknown demo claim.")
            };

            bool isDepartment =
                assignment.AssignmentType == AssignmentType.Department;

            var status = isDepartment
                ? "InDepartment"
                : "Received";

            // Read the updated status
            if (isDepartment && assignment.ComponentId.HasValue)
            {
                status = state.ComponentStatuses.GetValueOrDefault(
                    assignment.ComponentId.Value, status);
            }
            else
            {
                status = state.ClaimStatuses.GetValueOrDefault(
                    assignment.ClaimId, status);
            }

            return new PersonnelQueueDto
            {
                ClaimId = assignment.ClaimId,
                ComponentId = assignment.ComponentId,
                ClaimReference = reference,

                ComponentName = isDepartment
                    ? "Own vehicle damage"
                    : null,

                Status = status,
                DepartmentCode = assignment.DepartmentCode
            };
        }
    }

    // Return sample claim details with the current workflow status
    public PersonnelClaimDetailsDto ToClaimDetailsDto(
        ClaimAssignment assignment)
    {
        lock (state.SyncRoot)
        {
            var queueItem = ToQueueDto(assignment);

            bool isDepartment =
                assignment.AssignmentType == AssignmentType.Department;

            // Get the component ID
            Guid componentId;

            if (assignment.ComponentId.HasValue)
            {
                componentId = assignment.ComponentId.Value;
            }
            else if (queueItem.ClaimReference == "AMN-2026-000123")
            {
                componentId = Guid.Parse(
                    "77777777-7777-4777-8777-777777777777");
            }
            else
            {
                componentId = Guid.Parse(
                    "88888888-8888-4888-8888-888888888888");
            }

            // Read the current claim status
            var claimStatus = state.ClaimStatuses.GetValueOrDefault(
                assignment.ClaimId,
                isDepartment ? "DepartmentalProcessing" : "Received");

            // Read the current component status
            var componentStatus =
                state.ComponentStatuses.GetValueOrDefault(
                    componentId,
                    isDepartment ? "InDepartment" : "PendingRouting");

            return new PersonnelClaimDetailsDto
            {
                ClaimId = assignment.ClaimId,
                ClaimReference = queueItem.ClaimReference,
                Status = claimStatus,
                IsEscalated = state.EscalatedClaims.Contains(
                assignment.ClaimId),
                IncidentDate = "2026-12-14",
                Location = "Muscat",
                Description = "Car accident with vehicle damage",

                // Claim components
                Components = new List<PersonnelComponentDto>
                {
                    new PersonnelComponentDto
                    {
                        ComponentId = componentId,
                        Name = "Own vehicle damage",
                        Status = componentStatus
                    }
                },

                // Claim documents
                Documents = new List<PersonnelEvidenceDto>
                {
                    new PersonnelEvidenceDto
                    {
                        Name = "Police report",
                        FileName = "police-report.pdf",
                        Status = "AcceptedForIntake",
                        Reason = "Clear document"
                    },

                    new PersonnelEvidenceDto
                    {
                        Name = "Vehicle photo",
                        FileName = "vehicle.jpg",
                        Status = "ManualVerificationPending",
                        Reason = "Needs staff review"
                    }
                }
            };
        }
    }

    // Apply and save a supervisor transition in memory
    public PersonnelTransitionResponseDto ApplyTransition(
        PersonnelStaffFixture staff,
        string reference,
        PersonnelTransitionRequestDto request,
        PersonnelTransitionService transitionService,
        Guid? componentId = null)
    {
        lock (state.SyncRoot)
        {
            var assignments = GetAssignments();

            var assignment = assignments.FirstOrDefault(a =>
                ToQueueDto(a).ClaimReference == reference);

            if (assignment == null)
            {
                throw new KeyNotFoundException("Claim not found.");
            }

            var claim = ToClaimDetailsDto(assignment);

            // Use sample routing data for vehicle damage
            string? departmentCode = null;

            if (request.Action == "Forward" &&
                claim.Components.Any(c =>
                    c.ComponentId == componentId &&
                    c.Name == "Own vehicle damage"))
            {
                departmentCode = "vehicle_assessment";
            }

            // Validate the action before changing the state
            var result = transitionService.EvaluateTransition(
                staff,
                claim,
                assignments,
                request,
                componentId,
                departmentCode,
                state.EscalatedClaims.Contains(claim.ClaimId));

            // Save the updated claim status
            state.ClaimStatuses[claim.ClaimId] = result.ClaimStatus;

            // Forward the component to the department
            if (result.Action == "Forward")
            {
                state.ComponentStatuses[result.ComponentId!.Value] =
                    result.ComponentStatus!;

                state.DepartmentAssignments.Add(new ClaimAssignment
                {
                    Id = Guid.NewGuid(),
                    ClaimId = claim.ClaimId,
                    ComponentId = result.ComponentId,
                    DepartmentCode = result.DepartmentCode,
                    AssignmentType = AssignmentType.Department,
                    Status = AssignmentStatus.Active,
                    AssignedAt = DateTimeOffset.UtcNow
                });
            }

            // Escalate to the senior supervisor
            if (result.Action == "Escalate")
            {
                state.EscalatedClaims.Add(claim.ClaimId);
            }

            // Record the demo workflow action
            state.Actions.Add(new PersonnelDemoWorkflowAction
            {
                ClaimId = claim.ClaimId,
                ComponentId = result.ComponentId,
                ActorId = staff.Id,
                ActorRole = staff.Role,
                Action = request.Action,
                Reason = request.Reason,
                CreatedAt = DateTimeOffset.UtcNow
            });

            return result;
        }
    }
}