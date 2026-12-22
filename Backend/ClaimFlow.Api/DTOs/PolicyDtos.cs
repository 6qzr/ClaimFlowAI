namespace ClaimFlow.Api.DTOs;

// Shapes for the session and policy endpoints (docs/design/t1-identity-contracts.md).

public record SessionResponse(string Role, string VerificationStatus, List<string> Flags, DateTimeOffset ExpiresAt);

// One line in the policy list. Product and status come from the latest version.
public record PolicySummaryResponse(Guid Id, string PolicyNumber, string ProductCode, string Status);

// One policy with its latest version.
public record PolicyDetailResponse(
    Guid Id,
    string PolicyNumber,
    int VersionNumber,
    string ProductCode,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    Guid VehicleId,
    decimal InsuredValue);

// One version of a policy: in the history, or the version on an incident date.
// When no version covers the date, only PolicyId and Flag are filled (BR-POL-03).
public record PolicyVersionResponse(
    Guid PolicyId,
    Guid? VersionId,
    int? VersionNumber,
    string? ProductCode,
    string? Status,
    DateOnly? StartDate,
    DateOnly? EndDate,
    Guid? VehicleId,
    decimal? InsuredValue,
    string? Flag);


// A vehicle the session may see. Relationship: "owner", "policyholder", "authorised driver" or "insured".
public record VehicleResponse(Guid Id, string PlateNumber, string Make, string Model, int Year, string Relationship);

// A person who may be chosen as the driver in a claim. Role: "policyholder" or "authorised driver".
public record DriverResponse(Guid CustomerId, string FullName, string Role);
