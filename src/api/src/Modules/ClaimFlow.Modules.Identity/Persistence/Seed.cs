namespace ClaimFlow.Modules.Identity.Persistence;

/// <summary>
/// Synthetic customers, vehicles and policies for the scenarios in docs/design/t1-design-notes.md,
/// following BR section 9 (synthetic seed data). All names and numbers are fictional.
/// </summary>
internal static class Seed
{
    // Fixed IDs, so the seed and every test can refer to the same rows.
    public static readonly Guid Ahmed = new("10000000-0000-0000-0000-000000000001");
    public static readonly Guid Salim = new("10000000-0000-0000-0000-000000000002");
    public static readonly Guid Fatma = new("10000000-0000-0000-0000-000000000003");
    public static readonly Guid Khalid = new("10000000-0000-0000-0000-000000000004");
    public static readonly Guid Maryam = new("10000000-0000-0000-0000-000000000005");

    public static readonly Guid OmanLogistics = new("20000000-0000-0000-0000-000000000001");

    public static readonly Guid AhmedCamry = new("30000000-0000-0000-0000-000000000001");
    public static readonly Guid AhmedPatrol = new("30000000-0000-0000-0000-000000000002");
    public static readonly Guid SalimAccent = new("30000000-0000-0000-0000-000000000003");
    public static readonly Guid CompanyHilux = new("30000000-0000-0000-0000-000000000004");
    public static readonly Guid MaryamSportage = new("30000000-0000-0000-0000-000000000005");

    public static readonly Guid PolicyAhmedCamry = new("40000000-0000-0000-0000-000000000001");
    public static readonly Guid PolicyAhmedPatrol = new("40000000-0000-0000-0000-000000000002");
    public static readonly Guid PolicySalim = new("40000000-0000-0000-0000-000000000003");
    public static readonly Guid PolicyCompany = new("40000000-0000-0000-0000-000000000004");
    public static readonly Guid PolicyMaryamLapsed = new("40000000-0000-0000-0000-000000000005");

    public static readonly Guid CompanyVersion = new("50000000-0000-0000-0000-000000000005");

    public static readonly Customer[] Customers =
    [
        new() { Id = Ahmed, FullName = "Ahmed Al Harthy", CivilId = "10000001", Mobile = "91000001", LicenceNumber = "L-100001", LicenceExpiry = new(2029, 5, 31) },
        // Expired licence: flagged, never blocked (BR-ID-05).
        new() { Id = Salim, FullName = "Salim Al Balushi", CivilId = "10000002", Mobile = "91000002", LicenceNumber = "L-100002", LicenceExpiry = new(2026, 6, 30) },
        new() { Id = Fatma, FullName = "Fatma Al Hinai", CivilId = "10000003", Mobile = "91000003", LicenceNumber = "L-100003", LicenceExpiry = new(2028, 9, 30) },
        new() { Id = Khalid, FullName = "Khalid Al Rawahi", CivilId = "10000004", Mobile = "91000004", LicenceNumber = "L-100004", LicenceExpiry = new(2027, 11, 30) },
        new() { Id = Maryam, FullName = "Maryam Al Lawati", CivilId = "10000005", Mobile = "91000005", LicenceNumber = "L-100005", LicenceExpiry = new(2030, 1, 31) },
    ];

    public static readonly Company[] Companies =
    [
        new() { Id = OmanLogistics, Name = "Oman Logistics LLC", RegistrationNumber = "CR-1000001", Mobile = "92000001" },
    ];

    public static readonly Vehicle[] Vehicles =
    [
        new() { Id = AhmedCamry, PlateNumber = "1234 AB", Make = "Toyota", Model = "Camry", Year = 2021, RegistrationExpiry = new(2027, 3, 31) },
        new() { Id = AhmedPatrol, PlateNumber = "5678 CD", Make = "Nissan", Model = "Patrol", Year = 2019, RegistrationExpiry = new(2027, 1, 15) },
        // Expired registration: flagged, never blocked (BR-ID-05).
        new() { Id = SalimAccent, PlateNumber = "2468 EF", Make = "Hyundai", Model = "Accent", Year = 2018, RegistrationExpiry = new(2026, 9, 30) },
        new() { Id = CompanyHilux, PlateNumber = "1357 GH", Make = "Toyota", Model = "Hilux", Year = 2022, RegistrationExpiry = new(2027, 6, 30) },
        new() { Id = MaryamSportage, PlateNumber = "9753 JK", Make = "Kia", Model = "Sportage", Year = 2020, RegistrationExpiry = new(2027, 2, 28) },
    ];

    public static readonly VehicleOwner[] VehicleOwners =
    [
        new() { Id = new("60000000-0000-0000-0000-000000000001"), VehicleId = AhmedCamry, CustomerId = Ahmed },
        new() { Id = new("60000000-0000-0000-0000-000000000002"), VehicleId = AhmedPatrol, CustomerId = Ahmed },
        new() { Id = new("60000000-0000-0000-0000-000000000003"), VehicleId = SalimAccent, CustomerId = Salim },
        new() { Id = new("60000000-0000-0000-0000-000000000004"), VehicleId = CompanyHilux, CompanyId = OmanLogistics },
        new() { Id = new("60000000-0000-0000-0000-000000000005"), VehicleId = MaryamSportage, CustomerId = Maryam },
    ];

    public static readonly Policy[] Policies =
    [
        new() { Id = PolicyAhmedCamry, PolicyNumber = "AMN-POL-0001", PolicyholderCustomerId = Ahmed },
        new() { Id = PolicyAhmedPatrol, PolicyNumber = "AMN-POL-0002", PolicyholderCustomerId = Ahmed },
        new() { Id = PolicySalim, PolicyNumber = "AMN-POL-0003", PolicyholderCustomerId = Salim },
        // Company policyholder: Option B sends the OTP to the company's mobile (BR-ID-02).
        new() { Id = PolicyCompany, PolicyNumber = "AMN-POL-0004", PolicyholderCompanyId = OmanLogistics },
        new() { Id = PolicyMaryamLapsed, PolicyNumber = "AMN-POL-0005", PolicyholderCustomerId = Maryam },
    ];

    public static readonly PolicyVersion[] PolicyVersions =
    [
        // Two versions in one 12-month term: upgraded from Standard to Comprehensive on 1 October,
        // and still active for the final demo in January 2027 (BR-POL-01, BR-POL-02; review on #77).
        new() { Id = new("50000000-0000-0000-0000-000000000001"), PolicyId = PolicyAhmedCamry, VersionNumber = 1, StartDate = new(2026, 7, 1), EndDate = new(2026, 9, 30), Status = "superseded", ProductCode = "standard", VehicleId = AhmedCamry, InsuredValue = 8000m },
        new() { Id = new("50000000-0000-0000-0000-000000000002"), PolicyId = PolicyAhmedCamry, VersionNumber = 2, StartDate = new(2026, 10, 1), EndDate = new(2027, 6, 30), Status = "active", ProductCode = "comprehensive", VehicleId = AhmedCamry, InsuredValue = 8000m },
        new() { Id = new("50000000-0000-0000-0000-000000000003"), PolicyId = PolicyAhmedPatrol, VersionNumber = 1, StartDate = new(2026, 3, 1), EndDate = new(2027, 2, 28), Status = "active", ProductCode = "basic", VehicleId = AhmedPatrol, InsuredValue = 12000m },
        new() { Id = new("50000000-0000-0000-0000-000000000004"), PolicyId = PolicySalim, VersionNumber = 1, StartDate = new(2026, 2, 1), EndDate = new(2027, 1, 31), Status = "active", ProductCode = "standard", VehicleId = SalimAccent, InsuredValue = 4500m },
        new() { Id = CompanyVersion, PolicyId = PolicyCompany, VersionNumber = 1, StartDate = new(2026, 4, 1), EndDate = new(2027, 3, 31), Status = "active", ProductCode = "premium", VehicleId = CompanyHilux, InsuredValue = 15000m },
        // Lapsed in 2025: a 2026 incident date has no active version (BR-POL-03).
        new() { Id = new("50000000-0000-0000-0000-000000000006"), PolicyId = PolicyMaryamLapsed, VersionNumber = 1, StartDate = new(2025, 1, 1), EndDate = new(2025, 12, 31), Status = "lapsed", ProductCode = "comprehensive", VehicleId = MaryamSportage, InsuredValue = 9000m },
    ];

    // The company vehicle has two authorized drivers (BR-ID-06, BR section 9).
    public static readonly PolicyVersionDriver[] PolicyVersionDrivers =
    [
        new() { Id = new("70000000-0000-0000-0000-000000000001"), PolicyVersionId = CompanyVersion, CustomerId = Fatma },
        new() { Id = new("70000000-0000-0000-0000-000000000002"), PolicyVersionId = CompanyVersion, CustomerId = Khalid },
    ];
}
