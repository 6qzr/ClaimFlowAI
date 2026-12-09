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
/// A car. Its registration expiry is checked against the registry (BR-ID-05).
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

/// <summary>The registered owner of a vehicle: a person or a company, never both (BR-ID-06).</summary>
public sealed class VehicleOwner
{
    public Guid Id { get; set; }
    public Guid VehicleId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? CompanyId { get; set; }
}

/// <summary>The insurance contract. Its number never changes; everything that can change lives on a version (BR-POL-01).</summary>
public sealed class Policy
{
    public Guid Id { get; set; }
    public required string PolicyNumber { get; set; }
    public Guid? PolicyholderCustomerId { get; set; }
    public Guid? PolicyholderCompanyId { get; set; }
}

/// <summary>One period of a policy with its own product, vehicle and insured value (BR-POL-01, BR-POL-04).</summary>
public sealed class PolicyVersion
{
    public Guid Id { get; set; }
    public Guid PolicyId { get; set; }
    public required int VersionNumber { get; set; }
    public required DateOnly StartDate { get; set; }
    public required DateOnly EndDate { get; set; }
    // Display only: it is not updated when the dates pass. The incident-date lookup uses the dates (review on #77).
    public required string Status { get; set; }
    // T5's product code (admin.product); no foreign key because Identity migrates before Administration (D9).
    public required string ProductCode { get; set; }
    public Guid VehicleId { get; set; }
    public required decimal InsuredValue { get; set; }
}

/// <summary>An authorized driver named on one policy version (BR-ID-06).</summary>
public sealed class PolicyVersionDriver
{
    public Guid Id { get; set; }
    public Guid PolicyVersionId { get; set; }
    public Guid CustomerId { get; set; }
}

/// <summary>One OTP code. Only its hash is stored; it expires after 5 minutes and allows 3 attempts (BR-ID-03).</summary>
public sealed class OtpChallenge
{
    public Guid Id { get; set; }
    public required string Method { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PolicyId { get; set; }
    public required string Mobile { get; set; }
    public required string CodeHash { get; set; }
    public required string Status { get; set; }
    public int Attempts { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>A logged-in customer and what they may see; expires after 30 minutes without activity (BR-ID-04).</summary>
public sealed class VerifiedSession
{
    public Guid Id { get; set; }
    public required string Role { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PolicyId { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
    public required DateTimeOffset LastActivityAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public required string VerificationStatus { get; set; }
    public string? Flags { get; set; }
}
