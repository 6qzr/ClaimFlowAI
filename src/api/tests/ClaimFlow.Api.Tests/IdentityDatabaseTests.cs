using ClaimFlow.Modules.Identity.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>T1 (#14): the identity tables, their guards and the seed.</summary>
public sealed class IdentityDatabaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void The_nine_tables_live_in_the_identity_schema()
    {
        var tables = Model().GetEntityTypes()
            .Select(e => $"{e.GetSchema()}.{e.GetTableName()}").Order();

        Assert.Equal(
            ["identity.company", "identity.customer", "identity.otp_challenge", "identity.policy",
             "identity.policy_version", "identity.policy_version_driver", "identity.vehicle",
             "identity.vehicle_owner", "identity.verified_session"],
            tables);
    }

    [Fact]
    public void The_database_guards_the_values()
    {
        var checks = Model().GetEntityTypes().SelectMany(e => e.GetCheckConstraints()).Select(c => c.Name).ToHashSet();

        Assert.Superset(new HashSet<string?>
        {
            "ck_vehicle_owner_one_owner", "ck_policy_one_policyholder", "ck_policy_version_dates",
            "ck_otp_challenge_target", "ck_otp_challenge_attempts", "ck_verified_session_scope",
        }, checks);
    }

    // The overlap rule is hand-written SQL outside the EF model: regenerating the migration would drop it silently.
    [Fact]
    public void A_migration_adds_the_no_overlap_rule_for_policy_versions()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var migrations = context.GetService<IMigrationsAssembly>();

        var sql = migrations.Migrations.Values
            .Select(type => migrations.CreateMigration(type, context.Database.ProviderName!))
            .SelectMany(m => m.UpOperations).OfType<SqlOperation>().Select(o => o.Sql);

        Assert.Contains(sql, s => s.Contains("ex_policy_version_no_overlap") && s.Contains("'[]'"));
    }

    [Fact]
    public void The_two_version_policy_is_active_on_the_final_demo_day()
    {
        var policyId = Seeded<Policy>().Single(p => (string)p["PolicyNumber"]! == "AMN-POL-0001")["Id"];
        var versions = Seeded<PolicyVersion>().Where(v => Equals(v["PolicyId"], policyId)).ToList();
        var demoDay = new DateOnly(2027, 1, 14);

        Assert.True(versions.Count >= 2);
        Assert.Single(versions, v => (DateOnly)v["StartDate"]! <= demoDay && demoDay <= (DateOnly)v["EndDate"]!);
    }

    private IEnumerable<IDictionary<string, object?>> Seeded<T>() =>
        Model().FindEntityType(typeof(T))!.GetSeedData().Select(row => (IDictionary<string, object?>)row);

    /// <summary>The design-time model, the one <c>dotnet ef</c> builds migrations from.</summary>
    private IModel Model()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IdentityDbContext>().GetService<IDesignTimeModel>().Model;
    }
}