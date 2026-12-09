using ClaimFlow.SharedKernel.Business;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Documents.Persistence;

/// <summary>T3's tables, all in the <c>documents</c> schema, hanging off the shared claim (D9).</summary>
public sealed class DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "documents";

    protected override string Schema => SchemaName;

    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<ClaimDocument> Documents => Set<ClaimDocument>();
    public DbSet<DocumentFile> Files => Set<DocumentFile>();
    public DbSet<DocumentAnalysis> Analyses => Set<DocumentAnalysis>();
    public DbSet<ClaimSubmission> Submissions => Set<ClaimSubmission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseSharedClaimTables(); // foreign keys to business.claim, never migrated here
    }
}
