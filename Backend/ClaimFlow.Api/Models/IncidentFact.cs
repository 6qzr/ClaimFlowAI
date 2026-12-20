using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Models;

// One fact about the incident, such as incident_date or location.
// A fact the customer has not given stays Unknown with no value (BR-INC-03).
// At most one row per fact name in a claim, so saving a fact updates it.
[Index(nameof(ClaimId), nameof(Name), IsUnique = true)]
public class IncidentFact
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    // Filled in by EF Core when the fact is loaded.
    public Claim Claim { get; set; } = null!;

    public string Name { get; set; } = "";

    public string? Value { get; set; }

    public FactState State { get; set; }

    public FactSource Source { get; set; }

    // The customer's own words the value came from, if any.
    public string? SourceText { get; set; }
}
