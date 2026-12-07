using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ClaimFlow.SharedKernel.Persistence;

/// <summary>A module's registered database: its context type and its schema.</summary>
public sealed record ModuleDatabase(Type ContextType, string Schema);

public static class ModuleDatabaseExtensions
{
    public const string ConnectionStringName = "ClaimFlow";
    public const string HistoryTable = "__ef_migrations_history";

    /// <summary>
    /// Registers a module's context on the shared PostgreSQL database: its own schema, its own
    /// migrations history table in that schema, and snake_case table and column names.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : ModuleDbContext
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);

        services.AddDbContext<TContext>(options =>
        {
            if (connectionString is null)
                // No database configured (tests, `dotnet ef migrations add`): the model still builds.
                options.UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(HistoryTable, schema));
            else
                options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(HistoryTable, schema));

            options.UseSnakeCaseNamingConvention();
        });

        services.AddSingleton(new ModuleDatabase(typeof(TContext), schema));
        return services;
    }

    /// <summary>Applies every module's pending migrations, one module at a time.</summary>
    public static async Task MigrateModuleDatabasesAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(ModuleDatabaseExtensions));

        foreach (var database in services.GetServices<ModuleDatabase>())
        {
            await using var scope = services.CreateAsyncScope();
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(database.ContextType);
            await context.Database.MigrateAsync(ct);
            logger.LogInformation("Schema {Schema} is up to date ({Context})", database.Schema, database.ContextType.Name);
        }
    }
}
