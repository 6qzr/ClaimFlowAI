using ClaimFlow.Api.Models;

namespace ClaimFlow.Api.Repositories;

public interface IPersonnelRepository
{
    void Add(ClaimAssignment assignment);

    Task<List<ClaimAssignment>> GetForClaimAsync(Guid claimId);

    Task<ClaimAssignment?> GetByIdAsync(Guid id);

    Task SaveChangesAsync();
}