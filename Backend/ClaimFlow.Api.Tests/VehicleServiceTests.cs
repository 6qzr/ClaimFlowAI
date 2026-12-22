using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Vehicles a session may see (#112, BR-ID-06), with the seed data:
// Ahmed owns the Camry and the Patrol; the company Hilux names Fatma and Khalid as drivers.
public class VehicleServiceTests : IDisposable
{
    private static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Fatma = Guid.Parse("10000000-0000-0000-0000-000000000003");
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004"); // the company's

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public VehicleServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private VehicleService NewVehicleService()
    {
        var db = NewContext();
        return new(new IdentityRepository(db), new PolicyRepository(db));
    }

    // A session as sign-in would create it (the service only reads the role and the ids).
    private static VerifiedSession Session(string role, Guid? customerId, Guid? policyId) => new()
    {
        Id = Guid.NewGuid(),
        Role = role,
        CustomerId = customerId,
        PolicyId = policyId,
        CreatedAt = DateTimeOffset.UtcNow,
        LastActivityAt = DateTimeOffset.UtcNow,
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30),
        VerificationStatus = "verified",
    };

    [Fact]
    public async Task Owner_sees_both_vehicles_once_each()
    {
        var vehicles = await NewVehicleService().ListAsync(Session("customer-full", Ahmed, null));

        // The Camry is also on his policy, but it is listed once, as "owner".
        Assert.Equal(["1001 A", "1002 A"], vehicles.Select(v => v.PlateNumber).Order());
        Assert.All(vehicles, v => Assert.Equal("owner", v.Relationship));
    }

    [Fact]
    public async Task Authorised_driver_sees_the_company_vehicle_they_may_drive()
    {
        var vehicles = await NewVehicleService().ListAsync(Session("customer-full", Fatma, null));

        var hilux = Assert.Single(vehicles);
        Assert.Equal("3001 C", hilux.PlateNumber);
        Assert.Equal("authorised driver", hilux.Relationship);
    }

    [Fact]
    public async Task Option_b_sees_only_the_vehicle_on_its_policy()
    {
        var vehicles = await NewVehicleService().ListAsync(Session("customer-policy-only", null, Policy4));

        var hilux = Assert.Single(vehicles);
        Assert.Equal("insured", hilux.Relationship);
    }
}