using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Repositories;

public class PersonnelRepository : IPersonnelRepository
{
    private readonly ClaimFlowContext _context;

    public PersonnelRepository(ClaimFlowContext context)
    {
        _context = context;
    }

    // Add a new assignment
    public void Add(ClaimAssignment assignment)
    {
        _context.ClaimAssignments.Add(assignment);
    }

    // Get assignments for a specific claim
    public async Task<List<ClaimAssignment>> GetForClaimAsync(Guid claimId)
    {
        return await _context.ClaimAssignments
            .Where(a => a.ClaimId == claimId)
            .ToListAsync();
    }

    // Find an assignment by its ID
    public async Task<ClaimAssignment?> GetByIdAsync(Guid id)
    {
        return await _context.ClaimAssignments
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    // Save changes to the database
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
    // Return submitted claims within the staff member's scope.
public async Task<List<PersonnelQueueDto>?> GetQueueAsync(
    Guid staffId)
{
    var staff = await _context.StaffUsers
        .AsNoTracking()
        .SingleOrDefaultAsync(s =>
            s.Id == staffId && s.IsActive);

    if (staff == null)
    {
        return null;
    }

    var assignments = _context.ClaimAssignments
        .AsNoTracking()
        .Where(a =>
            a.Status == AssignmentStatus.Pending ||
            a.Status == AssignmentStatus.Active);

    var submittedClaims = _context.Claims
        .AsNoTracking()
        .Where(c =>
            c.Reference != null &&
            c.Status != ClaimStatus.Draft &&
            _context.ClaimSubmissions.Any(s =>
                s.ClaimId == c.Id));

    // Supervisors see only their assigned claims.
    if (staff.Role == PersonnelRoles.Supervisor ||
        staff.Role == PersonnelRoles.SeniorSupervisor)
    {
        assignments = assignments.Where(a =>
            a.AssignmentType == AssignmentType.Supervisor);

        if (staff.Role == PersonnelRoles.Supervisor)
        {
            assignments = assignments.Where(a =>
                a.AssignedUserId == staffId);
        }

        var rows = await (
            from assignment in assignments
            join claim in submittedClaims
                on assignment.ClaimId equals claim.Id
            orderby claim.Reference
            select new
            {
                claim.Id,
                claim.Reference,
                claim.Status
            }
        ).ToListAsync();

        return rows.Select(row => new PersonnelQueueDto
        {
            ClaimId = row.Id,
            ClaimReference = row.Reference!,
            Status = row.Status.ToString()
        }).ToList();
    }

    // Department officers see their own department's components.
     if (staff.Role == PersonnelRoles.DepartmentOfficer &&
    !string.IsNullOrWhiteSpace(staff.DepartmentCode))
    {
    // Inactive departments cannot access the work queue.
    var departmentIsActive = await _context.Departments
        .AsNoTracking()
        .AnyAsync(d =>
            d.Code == staff.DepartmentCode &&
            d.IsActive);

    if (!departmentIsActive)
    {
        return null;
    }

    assignments = assignments.Where(a =>
        a.AssignmentType == AssignmentType.Department &&
        a.DepartmentCode == staff.DepartmentCode);

        var rows = await (
            from assignment in assignments
            join claim in submittedClaims
                on assignment.ClaimId equals claim.Id
            join component in _context.ClaimComponents
                on assignment.ComponentId equals
                    (Guid?)component.Id
            join category in _context.ClaimCategories
                on component.CategoryCode equals category.Code
            where component.ClaimId == claim.Id
            orderby claim.Reference
            select new
            {
                ClaimId = claim.Id,
                claim.Reference,
                ComponentId = component.Id,
                ComponentName = category.Name,
                component.Status,
                assignment.DepartmentCode
            }
        ).ToListAsync();

        return rows.Select(row => new PersonnelQueueDto
        {
            ClaimId = row.ClaimId,
            ClaimReference = row.Reference!,
            ComponentId = row.ComponentId,
            ComponentName = row.ComponentName,
            Status = row.Status.ToString(),
            DepartmentCode = row.DepartmentCode
        }).ToList();
    }

    // Unsupported staff roles cannot access work queues.
    return null;
}
}