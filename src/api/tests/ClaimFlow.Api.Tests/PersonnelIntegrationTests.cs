using System.Net;
using System.Text.Json;
using ClaimFlow.Modules.Personnel.Persistence;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

public sealed class PersonnelIntegrationTests(
    WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void Personnel_context_uses_personnel_schema()
    {
        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<PersonnelDbContext>();

        Assert.Equal(
            "personnel",
            context.Model.GetDefaultSchema());
    }

    [Fact]
    public async Task Queue_endpoint_returns_safe_placeholder()
    {
        using var client = factory.CreateClientAs(Roles.Supervisor);

        var response = await client.GetAsync(
            "/api/personnel/queue");

        Assert.Equal(
            HttpStatusCode.NotImplemented,
            response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(content);

        Assert.Equal(
            "personnel_queue_not_ready",
            json.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Queue_placeholder_does_not_expose_claim_data()
    {
        using var client = factory.CreateClientAs(Roles.Supervisor);

        var response = await client.GetAsync(
            "/api/personnel/queue");

        var content = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(content);

        Assert.False(
            json.RootElement.TryGetProperty("items", out _));

        Assert.False(
            json.RootElement.TryGetProperty("claimId", out _));
    }
}
