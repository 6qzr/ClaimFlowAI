using ClaimFlow.Api.Models;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.DTOs;

namespace ClaimFlow.Api.Services;

public class PersonnelService
{
    // Check if the queue API is ready
    public bool IsQueueReady()
    {
        return false;
    }

    // Get assignments based on the staff role
    public List<ClaimAssignment> GetQueue(
        PersonnelStaffFixture staff,
        List<ClaimAssignment> assignments)
    {
        // Check if the staff member is active
        if (!staff.IsActive)
        {
            throw new UnauthorizedAccessException();
        }

        // Get only active and pending assignments
        var openAssignments = assignments.Where(a =>
            a.Status == AssignmentStatus.Active ||
            a.Status == AssignmentStatus.Pending);

        // Supervisors can only see their own assignments
        if (staff.Role == PersonnelRoles.Supervisor)
        {
            return openAssignments
                .Where(a =>
                    a.AssignmentType == AssignmentType.Supervisor &&
                    a.AssignedUserId == staff.Id)
                .ToList();
        }

        // Senior supervisors can see all supervisor assignments
        if (staff.Role == PersonnelRoles.SeniorSupervisor)
        {
            return openAssignments
                .Where(a =>
                    a.AssignmentType == AssignmentType.Supervisor)
                .ToList();
        }

        // Department officers can only see their department assignments
        if (staff.Role == PersonnelRoles.DepartmentOfficer &&
            !string.IsNullOrWhiteSpace(staff.DepartmentCode))
        {
            return openAssignments
                .Where(a =>
                    a.AssignmentType == AssignmentType.Department &&
                    a.DepartmentCode == staff.DepartmentCode)
                .ToList();
        }

        // Deny access for unsupported roles
        throw new UnauthorizedAccessException();
    }

        // Find a claim within the staff member's assigned queue
    public ClaimAssignment? GetClaimAssignment(
        Guid claimId,
        PersonnelStaffFixture staff,
        List<ClaimAssignment> assignments)
    {
        // Get only assignments that the staff member can access
        var queue = GetQueue(staff, assignments);

        // Find the requested claim
        var assignment = queue.FirstOrDefault(a =>
            a.ClaimId == claimId);

        return assignment;
    }

    // Assign a new claim to an available supervisor
    public ClaimAssignment? AssignClaim(
        Guid claimId,
        List<PersonnelStaffFixture> staff,
        List<ClaimAssignment> assignments)
    {
        // Check if the claim ID is valid
        if (claimId == Guid.Empty)
        {
            throw new ArgumentException("Claim ID is required.");
        }

        // Check if the claim already has an open assignment
        var existing = assignments.FirstOrDefault(a =>
            a.ClaimId == claimId &&
            a.AssignmentType == AssignmentType.Supervisor &&
            (a.Status == AssignmentStatus.Active ||
             a.Status == AssignmentStatus.Pending));

        // Prevent duplicate assignments
        if (existing != null)
        {
            return existing;
        }

        // BR-WF-02:
        // Select the active supervisor with the fewest open claims
        // If equal, select the supervisor who waited the longest
        var supervisor = staff
            .Where(s =>
                s.Role == PersonnelRoles.Supervisor &&
                s.IsActive)
            .OrderBy(s => CountOpenClaims(s.Id, assignments))
            .ThenBy(s => GetLastAssignment(s.Id, assignments))
            .ThenBy(s => s.Id)
            .FirstOrDefault();

        // Return null if no supervisor is available
        if (supervisor == null)
        {
            return null;
        }

        // Create a new assignment
        var assignment = new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            AssignedUserId = supervisor.Id,
            AssignmentType = AssignmentType.Supervisor,
            Status = AssignmentStatus.Active,
            AssignedAt = DateTimeOffset.UtcNow
        };

        // Add the new assignment to the list
        assignments.Add(assignment);

        return assignment;
    }

    // Count the supervisor's active and pending claims
    private int CountOpenClaims(
        Guid staffId,
        List<ClaimAssignment> assignments)
    {
        return assignments.Count(a =>
            a.AssignedUserId == staffId &&
            a.AssignmentType == AssignmentType.Supervisor &&
            (a.Status == AssignmentStatus.Active ||
             a.Status == AssignmentStatus.Pending));
    }

    // Get the date of the supervisor's last assignment
    private DateTimeOffset GetLastAssignment(
        Guid staffId,
        List<ClaimAssignment> assignments)
    {
        return assignments
            .Where(a =>
                a.AssignedUserId == staffId &&
                a.AssignmentType == AssignmentType.Supervisor)
            .Select(a => a.AssignedAt)
            .DefaultIfEmpty(DateTimeOffset.MinValue)
            .Max();
    }
}