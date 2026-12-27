using ClaimFlow.Api.Models;
using ClaimFlow.Api.DTOs;

namespace ClaimFlow.Api.Repositories;

public interface IPersonnelRepository
{
    void Add(ClaimAssignment assignment);

    Task<List<ClaimAssignment>> GetForClaimAsync(Guid claimId);

    Task<ClaimAssignment?> GetByIdAsync(Guid id);

    Task<List<PersonnelQueueDto>?> GetQueueAsync(Guid staffId);

    Task SaveChangesAsync();
}