using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Runs the service against a real (in-memory SQLite) database, so the unique indexes
// and the ownership query are tested the way they run, not against a fake.
public class IncidentServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public IncidentServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    // Same naming as Program.cs, so check constraints and raw SQL written with
    // snake_case column names work here too.
    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options);

    private IncidentService ServiceFor(string customerId) =>
        new(new IncidentRepository(NewContext()), new FixedCustomer(customerId));

    private record FixedCustomer(string Id) : ICurrentCustomer;

    [Fact]
    public async Task New_draft_starts_with_three_unknown_facts()
    {
        var draft = await ServiceFor("customer-a").CreateDraftAsync();

        Assert.Equal("Draft", draft.Status);
        Assert.Equal(["incident_date", "location", "description"], draft.Facts.Select(f => f.Name));
        Assert.All(draft.Facts, f =>
        {
            Assert.Equal("Unknown", f.State);
            Assert.Null(f.Value);
        });
    }

    [Fact]
    public async Task Draft_can_be_resumed_by_its_owner()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        var resumed = await ServiceFor("customer-a").GetDraftAsync(created.Id);

        Assert.NotNull(resumed);
        Assert.Equal(created.Id, resumed.Id);
    }

    [Fact]
    public async Task Another_customer_cannot_see_or_change_the_draft()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();
        var other = ServiceFor("customer-b");

        Assert.Null(await other.GetDraftAsync(created.Id));
        Assert.Null(await other.AddMessageAsync(created.Id, "hello"));
        Assert.Null(await other.SetFactAsync(created.Id, "location", "Muscat"));
    }

    [Fact]
    public async Task Messages_are_numbered_in_order()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        await ServiceFor("customer-a").AddMessageAsync(created.Id, "A car hit mine");
        var draft = await ServiceFor("customer-a").AddMessageAsync(created.Id, "  It was parked  ");

        Assert.NotNull(draft);
        Assert.Equal([1, 2], draft.Messages.Select(m => m.Seq));
        Assert.Equal("It was parked", draft.Messages[1].Text);
    }

    [Fact]
    public async Task Typed_fact_is_confirmed_and_clearing_it_makes_it_unknown()
    {
        var created = await ServiceFor("customer-a").CreateDraftAsync();

        var typed = await ServiceFor("customer-a").SetFactAsync(created.Id, "location", "City Centre Muscat");
        var location = typed!.Facts.Single(f => f.Name == "location");
        Assert.Equal(("City Centre Muscat", "Confirmed", "Customer"), (location.Value, location.State, location.Source));

        var cleared = await ServiceFor("customer-a").SetFactAsync(created.Id, "location", null);
        location = cleared!.Facts.Single(f => f.Name == "location");
        Assert.Equal((null, "Unknown"), (location.Value, location.State));
    }
}
