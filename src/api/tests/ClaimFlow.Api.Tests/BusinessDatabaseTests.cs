using ClaimFlow.SharedKernel.Business;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>Foundation task 2.4: the shared business tables and how modules reference them.</summary>
public sealed class BusinessDatabaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void Business_context_migrates_before_every_module()
    {
        var first = factory.Services.GetServices<ModuleDatabase>().First();

        Assert.Equal(typeof(BusinessDbContext), first.ContextType);
    }

    [Fact]
    public void Shared_tables_live_in_the_business_schema()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BusinessDbContext>();

        var tables = context.Model.GetEntityTypes().Select(e => $"{e.GetSchema()}.{e.GetTableName()}").Order();

        Assert.Equal(
            ["business.claim", "business.claim_audit_entry", "business.claim_component",
             "business.idempotency_record", "business.outbox_event", "business.processed_event"],
            tables);
    }

    [Fact]
    public void Reference_and_component_category_are_unique()
    {
        using var scope = factory.Services.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<BusinessDbContext>().Model;

        var reference = model.FindEntityType(typeof(Claim))!.GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(Claim.Reference)]));
        var category = model.FindEntityType(typeof(ClaimComponent))!.GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual(
                [nameof(ClaimComponent.ClaimId), nameof(ClaimComponent.CategoryCode)]));

        Assert.True(reference.IsUnique);
        Assert.True(category.IsUnique);
    }

    [Fact]
    public void Module_contexts_reference_claim_tables_without_migrating_them()
    {
        var options = new DbContextOptionsBuilder<SampleModuleContext>()
            .UseNpgsql().UseSnakeCaseNamingConvention().Options;
        using var context = new SampleModuleContext(options);
        // Migration settings live only in the design-time model, the one `dotnet ef` reads.
        var model = context.GetService<IDesignTimeModel>().Model;

        var claim = model.FindEntityType(typeof(Claim))!;

        Assert.Equal("business", claim.GetSchema());
        Assert.True(claim.IsTableExcludedFromMigrations());
        Assert.True(model.FindEntityType(typeof(ClaimComponent))!.IsTableExcludedFromMigrations());
    }

    /// <summary>How a module context (for example T2's) maps the shared claim tables.</summary>
    private sealed class SampleModuleContext(DbContextOptions<SampleModuleContext> options) : ModuleDbContext(options)
    {
        protected override string Schema => "sample";

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.UseSharedClaimTables();
        }
    }
}
