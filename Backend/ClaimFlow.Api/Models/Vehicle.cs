namespace ClaimFlow.Api.Models;

/// <summary>A car. An expired registration is flagged, never blocked (BR-ID-05).</summary>
public class Vehicle
{
    public Guid Id { get; set; }
    public required string PlateNumber { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public required int Year { get; set; }
    public required DateOnly RegistrationExpiry { get; set; }
}