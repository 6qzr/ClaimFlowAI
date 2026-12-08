using ClaimFlow.Modules.Incidents.Persistence;
using ClaimFlow.SharedKernel.Business;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>T2 task 1.1 (#15): the incident tables and how they hang off the shared claim.</summary>
public sealed class IncidentsDatabaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void The_four_tables_live_in_the_incidents_schema()
    {
        var tables = Model().GetEntityTypes()
            .Where(e => !e.IsTableExcludedFromMigrations())
            .Select(e => $"{e.GetSchema()}.{e.GetTableName()}").Order();

        Assert.Equal(
            ["incidents.component_suggestion", "incidents.incident_draft", "incidents.incident_fact", "incidents.incident_message"],
            tables);
    }

    [Fact]
    public void The_draft_id_is_the_claim_id_and_the_claim_is_never_migrated_here()
    {
        var model = Model();
        var toClaim = model.FindEntityType(typeof(IncidentDraft))!.GetForeignKeys()
            .Single(k => k.PrincipalEntityType.ClrType == typeof(Claim) && k.Properties[0].Name == nameof(IncidentDraft.ClaimId));

        Assert.True(toClaim.IsUnique);
        Assert.Equal("business", toClaim.PrincipalEntityType.GetSchema());
        Assert.True(model.FindEntityType(typeof(Claim))!.IsTableExcludedFromMigrations());
    }

    [Fact]
    public void Nothing_is_deleted_by_cascade_and_a_duplicate_alert_just_clears()
    {
        var keys = Model().GetEntityTypes()
            .Where(e => e.GetSchema() == IncidentsDbContext.SchemaName)
            .SelectMany(e => e.GetForeignKeys())
            .ToList();
        var duplicate = keys.Single(k => k.Properties[0].Name == nameof(IncidentDraft.DuplicateOf));

        Assert.Equal(DeleteBehavior.SetNull, duplicate.DeleteBehavior);
        Assert.All(keys.Where(k => k != duplicate), k => Assert.Equal(DeleteBehavior.Restrict, k.DeleteBehavior));
    }

    [Fact]
    public void One_fact_per_name_one_message_per_number_one_suggestion_per_category()
    {
        var model = Model();

        Assert.Equal(["ClaimId", "Name"], Key<IncidentFact>(model));
        Assert.Equal(["ClaimId", "Seq"], Key<IncidentMessage>(model));
        Assert.Equal(["ClaimId", "Category"], Key<ComponentSuggestion>(model));
    }

    [Fact]
    public void The_database_guards_the_values()
    {
        var checks = Model().GetEntityTypes().SelectMany(e => e.GetCheckConstraints()).Select(c => c.Name).ToHashSet();

        Assert.Superset(new HashSet<string?>
        {
            "ck_incident_fact_state", "ck_incident_fact_source", "ck_incident_fact_unknown",
            "ck_incident_fact_confidence", "ck_incident_message_author", "ck_component_suggestion_status",
        }, checks);
    }

    private static string[] Key<T>(IModel model) =>
        model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray();

    /// <summary>The design-time model, the one <c>dotnet ef</c> builds migrations from.</summary>
    private IModel Model()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IncidentsDbContext>().GetService<IDesignTimeModel>().Model;
    }
}
