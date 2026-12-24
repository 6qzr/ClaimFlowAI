using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class EventsControllerTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly ClaimFlowContext db;
    private readonly Guid claimId = Guid.NewGuid();

    public EventsControllerTests()
    {
        connection.Open();
        db = new(new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection).UseSnakeCaseNamingConvention().Options);
        db.Database.EnsureCreated();
        db.Claims.Add(new Claim { Id = claimId, ReporterId = "customer:1" });
        db.SaveChanges();
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    private Task<IActionResult> Send(Guid eventId, string type, Guid claim) =>
        new EventsController(new EventService(db)).Receive(new EventRequest(eventId, type, claim));

    [Fact]
    public async Task Saves_the_event_and_notifies_the_reporter()
    {
        var result = await Send(Guid.NewGuid(), "claim.received", claimId);

        Assert.IsType<AcceptedResult>(result);
        Assert.Single(db.ClaimEvents);
        Assert.Equal("customer:1", db.Notifications.Single().RecipientId);
    }

    [Fact]
    public async Task The_same_event_twice_notifies_once()
    {
        var eventId = Guid.NewGuid();
        await Send(eventId, "claim.closed", claimId);

        var result = await Send(eventId, "claim.closed", claimId);

        Assert.IsType<OkObjectResult>(result);
        Assert.Single(db.Notifications);
    }

    [Fact]
    public async Task A_copy_saved_first_by_another_request_gives_ok()
    {
        var eventId = Guid.NewGuid();
        // Just before our save, "another request" saves the same event
        db.SavingChanges += (_, _) => db.Database.ExecuteSql(
            $"INSERT INTO claim_events (id, type, claim_id, received_at) VALUES ({eventId}, 'claim.closed', {claimId}, {DateTimeOffset.UtcNow})");

        var result = await Send(eventId, "claim.closed", claimId);

        Assert.IsType<OkObjectResult>(result);
        Assert.Empty(db.Notifications.AsNoTracking());
    }

    [Fact]
    public async Task Routing_is_saved_without_a_notification()
    {
        await Send(Guid.NewGuid(), "component.routed", claimId);

        Assert.Single(db.ClaimEvents);
        Assert.Empty(db.Notifications);
    }

    [Fact]
    public async Task Rejects_an_unknown_type()
    {
        var result = await Send(Guid.NewGuid(), "claim.approved", claimId);

        Assert.Equal(400, ((ObjectResult)result).StatusCode);
        Assert.Empty(db.ClaimEvents);
    }

    [Fact]
    public async Task Rejects_a_claim_that_does_not_exist()
    {
        var result = await Send(Guid.NewGuid(), "claim.received", Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(db.ClaimEvents);
    }
}
