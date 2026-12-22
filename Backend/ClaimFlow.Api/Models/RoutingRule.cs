using System.ComponentModel.DataAnnotations;

namespace ClaimFlow.Api.Models;

// Which department gets the work
public class RoutingRule
{
    // A category code, or a warning flag such as "suspicious_evidence"
    [Key]
    public required string Code { get; set; }

    public required string DepartmentCode { get; set; }
}
