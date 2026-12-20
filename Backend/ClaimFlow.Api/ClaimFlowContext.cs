using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api;

// The one database context. Add a DbSet<T> for each table in Models/,
// then create a migration: dotnet ef migrations add <Name>
public class ClaimFlowContext(DbContextOptions<ClaimFlowContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<IncidentFact> IncidentFacts => Set<IncidentFact>();
    public DbSet<IncidentMessage> IncidentMessages => Set<IncidentMessage>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Store enums as text ("Draft", "Confirmed"), not numbers, so the data stays
        // readable in psql and reordering an enum can't change what old rows mean.
        modelBuilder.Entity<Claim>().Property(c => c.Status).HasConversion<string>();
        modelBuilder.Entity<IncidentFact>().Property(f => f.State).HasConversion<string>();
        modelBuilder.Entity<IncidentFact>().Property(f => f.Source).HasConversion<string>();
        modelBuilder.Entity<IncidentMessage>().Property(m => m.Author).HasConversion<string>();
        modelBuilder.Entity<ClaimDocument>().Property(d => d.Status).HasConversion<string>();
    }
}
