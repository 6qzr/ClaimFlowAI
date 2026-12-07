using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace ClaimFlow.Api.Health;

/// <summary>Checks that PostgreSQL answers a trivial query within a short timeout.</summary>
public sealed class DatabaseHealthCheck(string? connectionString) : IHealthCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy("Connection string 'ClaimFlow' is not configured.");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(timeout.Token);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(timeout.Token);
            return HealthCheckResult.Healthy("PostgreSQL reachable.");
        }
        catch (Exception)
        {
            // Deliberately no exception details: they can include host names or credentials.
            return HealthCheckResult.Unhealthy("PostgreSQL unreachable.");
        }
    }
}
