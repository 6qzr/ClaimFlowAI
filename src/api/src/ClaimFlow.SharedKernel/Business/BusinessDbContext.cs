using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.SharedKernel.Business;

/// <summary>
/// The shared tables of the foundation (design D9, task 2.4), in the <c>business</c> schema.
/// Any change to <c>claim</c> or <c>claim_component</c> needs approval from T2, T3 and T4.
/// </summary>
public sealed class BusinessDbContext(DbContextOptions<BusinessDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "business";

    protected override string Schema => SchemaName;

    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimComponent> ClaimComponents => Set<ClaimComponent>();
    public DbSet<ClaimAuditEntry> AuditEntries => Set<ClaimAuditEntry>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
}

public static class BusinessDatabaseExtensions
{
    /// <summary>
    /// Registers the shared context. Call it before <c>AddModules</c>: contexts migrate in
    /// registration order, and module tables have foreign keys to <c>business.claim</c>.
    /// </summary>
    public static IServiceCollection AddBusinessDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddModuleDbContext<BusinessDbContext>(configuration, BusinessDbContext.SchemaName);

    /// <summary>
    /// Lets a module context reference <c>claim</c> and <c>claim_component</c> (navigations and
    /// foreign keys) without creating them: the tables stay in the business migrations.
    /// Call it from the module context's <c>OnModelCreating</c>, after <c>base.OnModelCreating</c>.
    /// </summary>
    public static ModelBuilder UseSharedClaimTables(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ClaimConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimComponentConfiguration());
        modelBuilder.Entity<Claim>().ToTable(t => t.ExcludeFromMigrations());
        modelBuilder.Entity<ClaimComponent>().ToTable(t => t.ExcludeFromMigrations());
        return modelBuilder;
    }
}
