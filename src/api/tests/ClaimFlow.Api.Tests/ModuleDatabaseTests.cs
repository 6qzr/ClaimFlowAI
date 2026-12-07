using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>Design D9: each module owns one schema and keeps its own migrations history there.</summary>
public sealed class ModuleDatabaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void No_two_modules_share_a_schema()
    {
        var schemas = factory.Services.GetServices<ModuleDatabase>().Select(d => d.Schema).ToList();

        Assert.NotEmpty(schemas);
        Assert.Equal(schemas.Count, schemas.Distinct().Count());
    }

    [Fact]
    public void Each_context_uses_its_schema_for_tables_and_migrations_history()
    {
        using var scope = factory.Services.CreateScope();

        foreach (var database in scope.ServiceProvider.GetServices<ModuleDatabase>())
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(database.ContextType);
            var relational = RelationalOptionsExtension.Extract(context.GetService<IDbContextOptions>());

            Assert.Equal(database.Schema, context.Model.GetDefaultSchema());
            Assert.Equal(database.Schema, relational.MigrationsHistoryTableSchema);
            Assert.Equal(ModuleDatabaseExtensions.HistoryTable, relational.MigrationsHistoryTableName);
        }
    }
}
