using ClaimFlow.Modules.Administration.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>The T5 seed configuration matches the business rules. No database needed.</summary>
public sealed class AdministrationSeedTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private List<IDictionary<string, object?>> Seeded<T>()
    {
        using var scope = factory.Services.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AdministrationDbContext>()
            .GetService<IDesignTimeModel>().Model;
        return [.. model.FindEntityType(typeof(T))!.GetSeedData()];
    }

    [Fact]
    public void Deleting_a_row_never_deletes_others()
    {
        using var scope = factory.Services.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AdministrationDbContext>().Model;

        // Only T5's tables: the shared claim tables are mapped here but owned elsewhere.
        var keys = model.GetEntityTypes().Where(e => e.GetSchema() == AdministrationDbContext.SchemaName)
            .SelectMany(e => e.GetForeignKeys());

        Assert.All(keys, key => Assert.NotEqual(DeleteBehavior.Cascade, key.DeleteBehavior));
    }

    [Fact]
    public void Every_category_has_one_destination_and_all_but_other_have_documents()
    {
        var categories = Seeded<ClaimCategory>().Select(c => (string)c["Code"]!).ToList();
        var routed = Seeded<RoutingRule>().Select(r => r["CategoryCode"]).OfType<string>().ToList();
        var documented = Seeded<DocumentRule>().Select(r => (string)r["CategoryCode"]!).Distinct();

        Assert.Equal(8, categories.Count);
        Assert.Equal(categories.Order(), routed.Order());
        Assert.Equal(categories.Where(c => c != "other_uncertain").Order(), documented.Order());
    }
}
