using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Repositories;

public class PersonnelClaimDetailsRepository
{
    private readonly ClaimFlowContext _context;

    public PersonnelClaimDetailsRepository(
        ClaimFlowContext context)
    {
        _context = context;
    }

    // Get real claim details for an authorized supervisor.
    public async Task<PersonnelClaimDetailsDto?> GetClaimDetailsAsync(
        string reference,
        Guid staffId)
    {
        // Find an active staff member.
        var staff = await _context.StaffUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == staffId && s.IsActive);

        if (staff == null)
        {
            return null;
        }

        // Only supervisor roles are supported in this first step.
        if (staff.Role != PersonnelRoles.Supervisor &&
            staff.Role != PersonnelRoles.SeniorSupervisor)
        {
            return null;
        }

        bool isSenior =
            staff.Role == PersonnelRoles.SeniorSupervisor;

        // Find a submitted claim within the staff member's scope.
        var claim = await _context.Claims
            .AsNoTracking()
            .Include(c => c.Facts)
            .Include(c => c.Components)
            .FirstOrDefaultAsync(c =>
                c.Reference == reference &&
                c.Status != ClaimStatus.Draft &&
                _context.ClaimSubmissions.Any(s =>
                    s.ClaimId == c.Id) &&
                _context.ClaimAssignments.Any(a =>
                    a.ClaimId == c.Id &&
                    a.AssignmentType == AssignmentType.Supervisor &&
                    (a.Status == AssignmentStatus.Active ||
                     a.Status == AssignmentStatus.Pending) &&
                    (isSenior || a.AssignedUserId == staffId)));

        if (claim == null)
        {
            return null;
        }

        // Check whether the active assignment belongs to a senior supervisor.
        bool isEscalated = await _context.ClaimAssignments
            .AnyAsync(a =>
                a.ClaimId == claim.Id &&
                a.AssignmentType == AssignmentType.Supervisor &&
                (a.Status == AssignmentStatus.Active ||
                 a.Status == AssignmentStatus.Pending) &&
                _context.StaffUsers.Any(s =>
                    s.Id == a.AssignedUserId &&
                    s.Role == PersonnelRoles.SeniorSupervisor));

        // Get claim category names from T5.
        var categories = await _context.ClaimCategories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Code, c => c.Name);

        // Get documents and file versions from T3.
        var documents = await _context.ClaimDocuments
            .AsNoTracking()
            .Include(d => d.Files)
            .Where(d => d.ClaimId == claim.Id)
            .ToListAsync();

        // Read confirmed incident information from T2.
        string GetFact(string name)
        {
            return claim.Facts
                .FirstOrDefault(f =>
                    f.Name == name &&
                    f.State == FactState.Confirmed)
                ?.Value ?? "";
        }

        // Convert real database records into the personnel DTO.
        return new PersonnelClaimDetailsDto
        {
            ClaimId = claim.Id,

            ClaimReference = claim.Reference ?? "",

            Status = claim.Status.ToString(),

            IsEscalated = isEscalated,

            IncidentDate = GetFact("incident_date"),

            Location = GetFact("location"),

            Description = GetFact("description"),

            // Map real claim components.
            Components = claim.Components
                .Select(c => new PersonnelComponentDto
                {
                    ComponentId = c.Id,

                    Name = categories.GetValueOrDefault(
                        c.CategoryCode, c.CategoryCode),

                    Status = c.Status.ToString()
                })
                .ToList(),

            // Map real documents and their current file versions.
            Documents = documents
                .Select(d =>
                {
                    var file = d.Files.FirstOrDefault(f =>
                        f.Version == d.CurrentVersion);

                    return new PersonnelEvidenceDto
                    {
                        Name = d.DocumentTypeCode.Replace('_', ' '),

                        FileName = file?.OriginalName ?? "",

                        Status = d.Status.ToString(),

                        Reason = d.Reason ?? ""
                    };
                })
                .ToList()
        };
    }
}