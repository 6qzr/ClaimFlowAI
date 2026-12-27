using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

public class DepartmentClaimDetailsRepository
{
    private readonly ClaimFlowContext _context;

    public DepartmentClaimDetailsRepository(
        ClaimFlowContext context)
    {
        _context = context;
    }

    // Return only components assigned to the staff member's department.
    public async Task<PersonnelClaimDetailsDto?> GetClaimDetailsAsync(
        string reference,
        Guid staffId)
    {
        var rows = await (
            from staff in _context.StaffUsers.AsNoTracking()

            join department in _context.Departments
                on staff.DepartmentCode equals department.Code

            join assignment in _context.ClaimAssignments
                on department.Code equals assignment.DepartmentCode

            join claim in _context.Claims
                on assignment.ClaimId equals claim.Id

            join component in _context.ClaimComponents
                on assignment.ComponentId equals (Guid?)component.Id

            join category in _context.ClaimCategories
                on component.CategoryCode equals category.Code

            where staff.Id == staffId
                && staff.IsActive
                && staff.Role == PersonnelRoles.DepartmentOfficer
                && department.IsActive
                && assignment.AssignmentType == AssignmentType.Department
                && (assignment.Status == AssignmentStatus.Active ||
                    assignment.Status == AssignmentStatus.Pending)
                && claim.Reference == reference
                && claim.Status != ClaimStatus.Draft
                && component.ClaimId == claim.Id
                && _context.ClaimSubmissions.Any(s =>
                    s.ClaimId == claim.Id)

            orderby category.Name, component.Id

            select new
            {
                ClaimId = claim.Id,
                claim.Reference,
                ClaimStatus = claim.Status,
                ComponentId = component.Id,
                ComponentName = category.Name,
                ComponentStatus = component.Status
            }

        ).ToListAsync();

        // Do not reveal claims outside the department's scope.
        if (rows.Count == 0)
        {
            return null;
        }

        var first = rows[0];

        return new PersonnelClaimDetailsDto
        {
            ClaimId = first.ClaimId,

            ClaimReference = first.Reference ?? "",

            Status = first.ClaimStatus.ToString(),

            Components = rows.Select(row =>
                new PersonnelComponentDto
                {
                    ComponentId = row.ComponentId,
                    Name = row.ComponentName,
                    Status = row.ComponentStatus.ToString()
                }).ToList(),

            // Evidence access requires an agreed department policy.
            Documents = new List<PersonnelEvidenceDto>()
        };
    }
}