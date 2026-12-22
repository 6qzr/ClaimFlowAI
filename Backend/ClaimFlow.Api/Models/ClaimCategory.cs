using System.ComponentModel.DataAnnotations;

namespace ClaimFlow.Api.Models;

public class ClaimCategory
{
    // For example "windscreen". It never changes, because claims store it.
    [Key]
    public required string Code { get; set; }

    public required string Name { get; set; }

    public bool IsActive { get; set; } = true;
}
