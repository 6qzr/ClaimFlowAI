using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ClaimFlow.Api.Tests;

/// <summary>Spec platform-operations, requirement "Health checks", scenario "Database unreachable".</summary>
public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Port 1 refuses connections immediately, which simulates an unreachable database.
    private readonly WebApplicationFactory<Program> _app = factory.WithWebHostBuilder(host =>
        host.UseSetting("ConnectionStrings:ClaimFlow",
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1"));

    [Fact]
    public async Task Liveness_is_healthy_when_database_is_unreachable()
    {
        var response = await _app.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthBody>();
        Assert.Equal("Healthy", body!.Status);
    }

    [Fact]
    public async Task Readiness_is_unhealthy_and_names_the_database_when_unreachable()
    {
        var response = await _app.CreateClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthBody>();
        var database = Assert.Single(body!.Checks, check => check.Name == "database");
        Assert.Equal("Unhealthy", database.Status);
    }

    private sealed record HealthBody(string Status, List<HealthCheckBody> Checks);

    private sealed record HealthCheckBody(string Name, string Status, string? Description);
}
