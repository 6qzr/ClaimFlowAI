using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Repositories;

public class PersonnelDemoRepository
{
    private readonly Guid supervisorA =
        Guid.Parse("11111111-1111-4111-8111-111111111111");

    private readonly Guid supervisorB =
        Guid.Parse("22222222-2222-4222-8222-222222222222");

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

    // Return sample assignments for testing
    public List<ClaimAssignment> GetAssignments()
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

    // Convert a demo assignment into queue response data
    public PersonnelQueueDto ToQueueDto(ClaimAssignment assignment)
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

        return new PersonnelQueueDto
        {
            ClaimId = assignment.ClaimId,
            ComponentId = assignment.ComponentId,
            ClaimReference = reference,
            ComponentName = isDepartment
                ? "Own vehicle damage"
                : null,
            Status = isDepartment
                ? "InDepartment"
                : "Received",
            DepartmentCode = assignment.DepartmentCode
        };
    }

    // Return sample claim details
    public PersonnelClaimDetailsDto ToClaimDetailsDto(
        ClaimAssignment assignment)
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

        return new PersonnelClaimDetailsDto
        {
            ClaimId = assignment.ClaimId,
            ClaimReference = queueItem.ClaimReference,

            Status = isDepartment
                ? "DepartmentalProcessing"
                : "Received",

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

                    Status = isDepartment
                        ? "InDepartment"
                        : "PendingRouting"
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