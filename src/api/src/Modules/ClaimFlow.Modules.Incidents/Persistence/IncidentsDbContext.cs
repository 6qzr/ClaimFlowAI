using ClaimFlow.SharedKernel.Business;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Incidents.Persistence;

/// <summary>T2's tables, all in the <c>incidents</c> schema, hanging off the shared claim (design D1).</summary>
public sealed class IncidentsDbContext(DbContextOptions<IncidentsDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "incidents";

    protected override string Schema => SchemaName;

    public DbSet<IncidentDraft> Drafts => Set<IncidentDraft>();
    public DbSet<IncidentFact> Facts => Set<IncidentFact>();
    public DbSet<IncidentMessage> Messages => Set<IncidentMessage>();
    public DbSet<ComponentSuggestion> Suggestions => Set<ComponentSuggestion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseSharedClaimTables(); // foreign keys to business.claim, never migrated here
    }
}
