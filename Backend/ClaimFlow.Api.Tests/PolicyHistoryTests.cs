using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Policy history (#117, BR-POL-02, BR-POL-03), with the seed data.
// AMN-POL-0001 (Ahmed): v1 standard 1 Jul - 30 Sep 2026, v2 comprehensive 1 Oct 2026 - 30 Jun 2027.
public class PolicyHistoryTests : IDisposable
{
    private static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001"); // Ahmed's
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004"); // the company's

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    // Ahmed signed in with Option A (the service only reads the role and the ids).
    private readonly VerifiedSession ahmed = new()
    {
        Id = Guid.NewGuid(),
        Role = "customer-full",
        CustomerId = Ahmed,
        CreatedAt = DateTimeOffset.UtcNow,
        LastActivityAt = DateTimeOffset.UtcNow,
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30),
        VerificationStatus = "verified",
    };

    public PolicyHistoryTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private PolicyService NewPolicyService() => new(new PolicyRepository(NewContext()));

    [Fact]
    public async Task History_lists_every_version_oldest_first()
    {
        var versions = await NewPolicyService().ListVersionsAsync(ahmed, Policy1);

        Assert.Equal([1, 2], versions!.Select(v => v.VersionNumber));
        Assert.Equal(["standard", "comprehensive"], versions!.Select(v => v.ProductCode));
    }

    [Fact]
    public async Task Incident_date_gets_the_version_in_force_that_day_not_todays()
    {
        var version = await NewPolicyService().GetVersionOnDateAsync(ahmed, Policy1, new DateOnly(2026, 8, 15));

        Assert.Equal(1, version!.VersionNumber);
        Assert.Equal("standard", version.ProductCode);
        Assert.Null(version.Flag);
    }

    [Fact]
    public async Task Last_day_of_a_version_still_counts()
    {
        var version = await NewPolicyService().GetVersionOnDateAsync(ahmed, Policy1, new DateOnly(2026, 9, 30));

        Assert.Equal(1, version!.VersionNumber);
    }

    [Fact]
    public async Task Date_with_no_version_is_flagged_not_refused()
    {
        var version = await NewPolicyService().GetVersionOnDateAsync(ahmed, Policy1, new DateOnly(2026, 1, 1));

        Assert.Null(version!.VersionId);
        Assert.Equal("no active policy on incident date", version.Flag);
    }

    [Fact]
    public async Task Someone_elses_policy_history_is_not_found()
    {
        Assert.Null(await NewPolicyService().ListVersionsAsync(ahmed, Policy4));
        Assert.Null(await NewPolicyService().GetVersionOnDateAsync(ahmed, Policy4, new DateOnly(2026, 8, 15)));
    }
}