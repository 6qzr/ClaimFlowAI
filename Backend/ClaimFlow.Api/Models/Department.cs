using System.ComponentModel.DataAnnotations;

namespace ClaimFlow.Api.Models;

public class Department
{
    // Lowercase with underscores, for example "vehicle_assessment". It never changes.
    [Key]
    public required string Code { get; set; }

    public required string Name { get; set; }

    // Departments are switched off, never deleted, because old claims still point to them
    public bool IsActive { get; set; } = true;
}
