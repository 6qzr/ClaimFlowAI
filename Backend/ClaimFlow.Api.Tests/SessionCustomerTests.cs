using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Was the policy in force on the incident date? Uses the seed data (Data/IdentitySeed.cs):
//   AMN-POL-0001: superseded 1 Jul - 30 Sep 2026, active 1 Oct 2026 - 30 Jun 2027
//   AMN-POL-0005: lapsed 1 Jan - 31 Dec 2025
public class SessionCustomerTests : IDisposable
{
    private static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy5 = Guid.Parse("40000000-0000-0000-0000-000000000005");

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public SessionCustomerTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private SessionCustomer AhmedSignedIn()
    {
        var customer = new SessionCustomer(new PolicyService(new PolicyRepository(NewContext())), new VehicleService(new IdentityRepository(NewContext()), new PolicyRepository(NewContext())));
        var now = DateTimeOffset.UtcNow;
        customer.Use(new VerifiedSession
        {
            Id = Guid.NewGuid(),
            Role = "customer-full",
            CustomerId = Ahmed,
            VerificationStatus = "verified",
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddMinutes(30),
        });
        return customer;
    }

    [Theory]
    [InlineData("2026-12-20", null)]                           // active version
    [InlineData("2026-08-15", null)]                           // superseded, but in force then
    [InlineData("2026-06-30", SessionCustomer.NoActivePolicy)] // before the policy started
    public async Task Flags_a_date_with_no_version_in_force(string date, string? flag)
    {
        Assert.Equal(flag, await AhmedSignedIn().PolicyFlagOnAsync(Policy1, DateOnly.Parse(date)));
    }

    [Fact]
    public async Task Flags_a_lapsed_version_for_a_person_to_check()
    {
        Assert.Equal(SessionCustomer.PolicyLapsed, await AhmedSignedIn().PolicyFlagOnAsync(Policy5, new DateOnly(2025, 6, 1)));
    }

    // The draft uses T1's own lists, so Ahmed sees his two cars and two policies, not the company's.
    [Fact]
    public async Task Lists_the_cars_and_policies_by_T1s_scope_rules()
    {
        var ahmed = AhmedSignedIn();

        Assert.Equal(2, (await ahmed.ListVehicleIdsAsync()).Count);
        Assert.Equal(
            [Guid.Parse("40000000-0000-0000-0000-000000000001"), Guid.Parse("40000000-0000-0000-0000-000000000005")],
            (await ahmed.ListPolicyIdsAsync()).Order());
    }
}
