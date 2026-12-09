using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClaimFlow.Api.Health;

/// <summary>
/// Liveness and readiness endpoints required by the platform-operations spec.
/// </summary>
public static class HealthCheckSetup
{
    private const string ReadyTag = "ready";

    public static IServiceCollection AddPlatformHealthChecks(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(new DatabaseHealthCheck(configuration.GetConnectionString("ClaimFlow")));
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [ReadyTag]);
        return services;
    }

    public static IEndpointRouteBuilder MapPlatformHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        // Liveness runs no dependency checks: a database outage must not make Docker restart the API.
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteJsonAsync,
        }).AllowAnonymous(); // Docker and CI call these without a token

        // Readiness reports every dependency by name, and answers 503 when any of them is unhealthy.
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(ReadyTag),
            ResponseWriter = WriteJsonAsync,
        }).AllowAnonymous(); // Docker and CI call these without a token

        return endpoints;
    }

    private static Task WriteJsonAsync(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
            }),
        });
}
