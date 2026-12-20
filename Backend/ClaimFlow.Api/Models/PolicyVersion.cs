namespace ClaimFlow.Api.Models;

/// <summary>One period of a policy with its own product, vehicle and insured value (BR-POL-01, BR-POL-04).</summary>
public class PolicyVersion
{
    public Guid Id { get; set; }
    public Guid PolicyId { get; set; }
    public required int VersionNumber { get; set; }
    public required DateOnly StartDate { get; set; }
    public required DateOnly EndDate { get; set; }
    public required string Status { get; set; }
    public required string ProductCode { get; set; }
    public Guid VehicleId { get; set; }
    public required decimal InsuredValue { get; set; }
}