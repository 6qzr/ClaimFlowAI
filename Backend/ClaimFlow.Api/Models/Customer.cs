namespace ClaimFlow.Api.Models;

/// <summary>A real person who can log in (BR-ID-01).</summary>
public class Customer
{
    public Guid Id { get; set; }
    public required string FullName { get; set; }
    public required string CivilId { get; set; }
    public required string Mobile { get; set; }
    public required string LicenceNumber { get; set; }
    public required DateOnly LicenceExpiry { get; set; }
}
