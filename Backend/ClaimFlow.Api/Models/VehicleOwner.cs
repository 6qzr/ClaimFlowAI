namespace ClaimFlow.Api.Models;

/// <summary>Who owns a vehicle: a person or a company, never both (BR-ID-06).</summary>
public class VehicleOwner
{
    public Guid Id { get; set; }
    public Guid VehicleId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? CompanyId { get; set; }
}