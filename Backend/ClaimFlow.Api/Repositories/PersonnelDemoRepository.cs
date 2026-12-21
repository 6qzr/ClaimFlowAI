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

    // Return a synthetic staff member for the demo.
    public PersonnelStaffFixture? GetStaff(string scenario)
    {
        if (scenario == "supervisor")
        {
            return new PersonnelStaffFixture
            {
                Id = supervisorA,
                Name = "Supervisor A",
                Role = "Supervisor",
                IsActive = true
            };
        }

        if (scenario == "senior")
        {
            return new PersonnelStaffFixture
            {
                Name = "Senior Supervisor",
                Role = "SeniorSupervisor",
                IsActive = true
            };
        }

        if (scenario == "department")
        {
            return new PersonnelStaffFixture
            {
                Name = "Department Officer",
                Role = "DepartmentOfficer",
                DepartmentCode = "vehicle_assessment",
                IsActive = true
            };
        }

        return null;
    }

    // Return synthetic assignments for testing.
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
}