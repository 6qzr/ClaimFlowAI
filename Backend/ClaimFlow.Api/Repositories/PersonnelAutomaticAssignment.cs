using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

internal static class PersonnelAutomaticAssignment
{
    public static async Task StageAsync(
        ClaimFlowContext db,
        Guid claimId,
        DateTimeOffset assignedAt)
    {
        // Prevent another open assignment for the same claim.
        var alreadyAssigned = await db.ClaimAssignments
            .AnyAsync(a =>
                a.ClaimId == claimId &&
                a.AssignmentType == AssignmentType.Supervisor &&
                (a.Status == AssignmentStatus.Pending ||
                 a.Status == AssignmentStatus.Active));

        if (alreadyAssigned)
        {
            return;
        }

        // Find active supervisors.
        var supervisors = await db.StaffUsers
            .AsNoTracking()
            .Where(s =>
                s.IsActive &&
                s.Role == PersonnelRoles.Supervisor)
            .Select(s => s.Id)
            .ToListAsync();

        // Keep the claim unassigned if no supervisor is available.
        if (supervisors.Count == 0)
        {
            return;
        }

        // Get supervisor assignment history.
        var assignments = await db.ClaimAssignments
            .AsNoTracking()
            .Where(a =>
                a.AssignmentType == AssignmentType.Supervisor &&
                a.AssignedUserId.HasValue &&
                supervisors.Contains(a.AssignedUserId.Value))
            .ToListAsync();

        var history = assignments.ToLookup(
            a => a.AssignedUserId!.Value);

        // BR-WF-02: fewest open claims, then longest waiting.
        var supervisorId = supervisors
            .OrderBy(id => history[id].Count(a =>
                a.Status == AssignmentStatus.Pending ||
                a.Status == AssignmentStatus.Active))
            .ThenBy(id => history[id]
                .Select(a => a.AssignedAt)
                .DefaultIfEmpty(DateTimeOffset.MinValue)
                .Max())
            .ThenBy(id => id)
            .First();

        db.ClaimAssignments.Add(new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            AssignedUserId = supervisorId,
            AssignmentType = AssignmentType.Supervisor,
            Status = AssignmentStatus.Active,
            AssignedAt = assignedAt
        });
    }
}