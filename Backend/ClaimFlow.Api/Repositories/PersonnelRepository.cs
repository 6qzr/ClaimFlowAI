using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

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
}