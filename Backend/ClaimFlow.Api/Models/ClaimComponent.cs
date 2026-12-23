using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Models;

// One part of the claim, such as windscreen or theft: a category from T5's list that the
// customer confirmed (BR-INC-04). Each category at most once per claim, so overlapping damage
// isn't counted twice. T4 routes each component to a department.
[Index(nameof(ClaimId), nameof(CategoryCode), IsUnique = true)]
public class ClaimComponent
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    // Filled in by EF Core when the component is loaded.
    public Claim Claim { get; set; } = null!;

    public string CategoryCode { get; set; } = "";

    public ComponentStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
