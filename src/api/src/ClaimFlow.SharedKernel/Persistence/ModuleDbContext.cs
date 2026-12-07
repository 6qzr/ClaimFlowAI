using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.SharedKernel.Persistence;

/// <summary>
/// Base class for a module's EF Core context (design D9). Every table of the module lives in
/// the module's own PostgreSQL schema, so no module can create or change another's tables.
/// </summary>
public abstract class ModuleDbContext(DbContextOptions options) : DbContext(options)
{
    /// <summary>The module's schema. Use the same constant when registering the context.</summary>
    protected abstract string Schema { get; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        // Entity mappings live next to the entities, as IEntityTypeConfiguration<T> classes.
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }
}
