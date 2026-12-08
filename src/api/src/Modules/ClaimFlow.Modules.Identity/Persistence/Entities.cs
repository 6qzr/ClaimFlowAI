namespace ClaimFlow.Modules.Identity.Persistence;

/// <summary>A real person who can log in (BR-ID-01).</summary>
public sealed class Customer
{
    public Guid Id { get; set; }
    public required string FullName { get; set; }
    public required string CivilId { get; set; }
    public required string Mobile { get; set; }
    public required string LicenceNumber { get; set; }
    public required DateOnly LicenceExpiry { get; set; }
}

/// <summary>
/// A company that owns vehicles or holds policies. Its mobile receives Option B OTPs (BR-ID-02).
/// </summary>
public sealed class Company
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string RegistrationNumber { get; set; }
    public required string Mobile { get; set; }
}

/// <summary>
/// A car. Its registration expiry is checked againts the registry (BR-ID-05).
/// </summary>
public sealed class Vehicle
{
    public Guid Id { get; set; }
    public required string PlateNumber { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public required int Year { get; set; }
    public required DateOnly RegistrationExpiry { get; set; }
}

