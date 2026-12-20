using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

// Demo data for T1 (business rules, section 9). The migration inserts it.
// Ids are fixed so other modules and tests can point to the same rows.
//
// Test cases this data covers:
//   Ahmed  - normal customer with two vehicles; AMN-POL-0001 has two versions
//   Salim  - expired licence and expired registration (flagged, not blocked)
//   Fatma, Khalid - authorised drivers of the company vehicle
//   Maryam - registry discrepancy (the registry mock, issue #117, returns a different name)
//   Oman Logistics LLC - company policy, opened with the policy number only (Option B)
//   AMN-POL-0005 - lapsed policy
// The open claim for duplicate detection belongs to T2's claims table.
public static class IdentitySeed
{
    // Customers
    static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    static readonly Guid Salim = Guid.Parse("10000000-0000-0000-0000-000000000002");
    static readonly Guid Fatma = Guid.Parse("10000000-0000-0000-0000-000000000003");
    static readonly Guid Khalid = Guid.Parse("10000000-0000-0000-0000-000000000004");
    static readonly Guid Maryam = Guid.Parse("10000000-0000-0000-0000-000000000005");

    // Company
    static readonly Guid OmanLogistics = Guid.Parse("20000000-0000-0000-0000-000000000001");

    // Vehicles
    static readonly Guid Camry = Guid.Parse("30000000-0000-0000-0000-000000000001");
    static readonly Guid Patrol = Guid.Parse("30000000-0000-0000-0000-000000000002");
    static readonly Guid Accent = Guid.Parse("30000000-0000-0000-0000-000000000003");
    static readonly Guid Hilux = Guid.Parse("30000000-0000-0000-0000-000000000004");
    static readonly Guid Sportage = Guid.Parse("30000000-0000-0000-0000-000000000005");

    // Policies
    static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    static readonly Guid Policy2 = Guid.Parse("40000000-0000-0000-0000-000000000002");
    static readonly Guid Policy3 = Guid.Parse("40000000-0000-0000-0000-000000000003");
    static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004");
    static readonly Guid Policy5 = Guid.Parse("40000000-0000-0000-0000-000000000005");

    // Policy versions
    static readonly Guid Policy1V1 = Guid.Parse("50000000-0000-0000-0000-000000000001");
    static readonly Guid Policy1V2 = Guid.Parse("50000000-0000-0000-0000-000000000002");
    static readonly Guid Policy2V1 = Guid.Parse("50000000-0000-0000-0000-000000000003");
    static readonly Guid Policy3V1 = Guid.Parse("50000000-0000-0000-0000-000000000004");
    static readonly Guid Policy4V1 = Guid.Parse("50000000-0000-0000-0000-000000000005");
    static readonly Guid Policy5V1 = Guid.Parse("50000000-0000-0000-0000-000000000006");

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasData(
            new Customer { Id = Ahmed, FullName = "Ahmed Al Balushi", CivilId = "10000001", Mobile = "+96891000001", LicenceNumber = "LIC-1001", LicenceExpiry = new DateOnly(2028, 5, 1) },
            // Expired licence: login works, but the session is flagged (BR-ID-05)
            new Customer { Id = Salim, FullName = "Salim Al Hinai", CivilId = "10000002", Mobile = "+96891000002", LicenceNumber = "LIC-1002", LicenceExpiry = new DateOnly(2026, 3, 1) },
            new Customer { Id = Fatma, FullName = "Fatma Al Rawahi", CivilId = "10000003", Mobile = "+96891000003", LicenceNumber = "LIC-1003", LicenceExpiry = new DateOnly(2029, 1, 15) },
            new Customer { Id = Khalid, FullName = "Khalid Al Amri", CivilId = "10000004", Mobile = "+96891000004", LicenceNumber = "LIC-1004", LicenceExpiry = new DateOnly(2027, 8, 20) },
            new Customer { Id = Maryam, FullName = "Maryam Al Lawati", CivilId = "10000005", Mobile = "+96891000005", LicenceNumber = "LIC-1005", LicenceExpiry = new DateOnly(2028, 11, 30) });

        modelBuilder.Entity<Company>().HasData(
            new Company { Id = OmanLogistics, Name = "Oman Logistics LLC", RegistrationNumber = "CR-500001", Mobile = "+96824000001" });

        modelBuilder.Entity<Vehicle>().HasData(
            new Vehicle { Id = Camry, PlateNumber = "1001 A", Make = "Toyota", Model = "Camry", Year = 2022, RegistrationExpiry = new DateOnly(2027, 6, 30) },
            new Vehicle { Id = Patrol, PlateNumber = "1002 A", Make = "Nissan", Model = "Patrol", Year = 2020, RegistrationExpiry = new DateOnly(2027, 2, 28) },
            // Expired registration: flagged, not blocked (BR-ID-05)
            new Vehicle { Id = Accent, PlateNumber = "2001 B", Make = "Hyundai", Model = "Accent", Year = 2018, RegistrationExpiry = new DateOnly(2026, 5, 1) },
            new Vehicle { Id = Hilux, PlateNumber = "3001 C", Make = "Toyota", Model = "Hilux", Year = 2023, RegistrationExpiry = new DateOnly(2027, 9, 30) },
            new Vehicle { Id = Sportage, PlateNumber = "4001 D", Make = "Kia", Model = "Sportage", Year = 2021, RegistrationExpiry = new DateOnly(2027, 4, 15) });

        // Who owns each vehicle: a person OR a company
        modelBuilder.Entity<VehicleOwner>().HasData(
            new VehicleOwner { Id = Guid.Parse("60000000-0000-0000-0000-000000000001"), VehicleId = Camry, CustomerId = Ahmed },
            new VehicleOwner { Id = Guid.Parse("60000000-0000-0000-0000-000000000002"), VehicleId = Patrol, CustomerId = Ahmed },
            new VehicleOwner { Id = Guid.Parse("60000000-0000-0000-0000-000000000003"), VehicleId = Accent, CustomerId = Salim },
            new VehicleOwner { Id = Guid.Parse("60000000-0000-0000-0000-000000000004"), VehicleId = Hilux, CompanyId = OmanLogistics },
            new VehicleOwner { Id = Guid.Parse("60000000-0000-0000-0000-000000000005"), VehicleId = Sportage, CustomerId = Maryam });

        // Each policy is held by a person OR a company
        modelBuilder.Entity<Policy>().HasData(
            new Policy { Id = Policy1, PolicyNumber = "AMN-POL-0001", PolicyholderCustomerId = Ahmed },
            new Policy { Id = Policy2, PolicyNumber = "AMN-POL-0002", PolicyholderCustomerId = Salim },
            new Policy { Id = Policy3, PolicyNumber = "AMN-POL-0003", PolicyholderCustomerId = Maryam },
            new Policy { Id = Policy4, PolicyNumber = "AMN-POL-0004", PolicyholderCompanyId = OmanLogistics },
            new Policy { Id = Policy5, PolicyNumber = "AMN-POL-0005", PolicyholderCustomerId = Ahmed });

        // Every product appears once: basic, standard, comprehensive, premium (BR-COV-01)
        modelBuilder.Entity<PolicyVersion>().HasData(
            // AMN-POL-0001 has two versions: upgraded from standard to comprehensive on 1 Oct
            new PolicyVersion { Id = Policy1V1, PolicyId = Policy1, VersionNumber = 1, StartDate = new DateOnly(2026, 7, 1), EndDate = new DateOnly(2026, 9, 30), Status = "superseded", ProductCode = "standard", VehicleId = Camry, InsuredValue = 9500.000m },
            new PolicyVersion { Id = Policy1V2, PolicyId = Policy1, VersionNumber = 2, StartDate = new DateOnly(2026, 10, 1), EndDate = new DateOnly(2027, 6, 30), Status = "active", ProductCode = "comprehensive", VehicleId = Camry, InsuredValue = 9500.000m },
            new PolicyVersion { Id = Policy2V1, PolicyId = Policy2, VersionNumber = 1, StartDate = new DateOnly(2026, 1, 1), EndDate = new DateOnly(2026, 12, 31), Status = "active", ProductCode = "basic", VehicleId = Accent, InsuredValue = 2500.000m },
            new PolicyVersion { Id = Policy3V1, PolicyId = Policy3, VersionNumber = 1, StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2027, 5, 31), Status = "active", ProductCode = "standard", VehicleId = Sportage, InsuredValue = 7000.000m },
            new PolicyVersion { Id = Policy4V1, PolicyId = Policy4, VersionNumber = 1, StartDate = new DateOnly(2026, 3, 1), EndDate = new DateOnly(2027, 2, 28), Status = "active", ProductCode = "premium", VehicleId = Hilux, InsuredValue = 14000.000m },
            // Lapsed: ended last year and was not renewed
            new PolicyVersion { Id = Policy5V1, PolicyId = Policy5, VersionNumber = 1, StartDate = new DateOnly(2025, 1, 1), EndDate = new DateOnly(2025, 12, 31), Status = "lapsed", ProductCode = "basic", VehicleId = Patrol, InsuredValue = 6000.000m });

        // Fatma and Khalid may drive the company Hilux
        modelBuilder.Entity<PolicyVersionDriver>().HasData(
            new PolicyVersionDriver { Id = Guid.Parse("70000000-0000-0000-0000-000000000001"), PolicyVersionId = Policy4V1, CustomerId = Fatma },
            new PolicyVersionDriver { Id = Guid.Parse("70000000-0000-0000-0000-000000000002"), PolicyVersionId = Policy4V1, CustomerId = Khalid });
    }
}
