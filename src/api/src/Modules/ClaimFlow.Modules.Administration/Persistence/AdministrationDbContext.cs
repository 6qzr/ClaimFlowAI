using ClaimFlow.SharedKernel.Business;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Administration.Persistence;

/// <summary>T5's tables, all in the <c>admin</c> schema.</summary>
public sealed class AdministrationDbContext(DbContextOptions<AdministrationDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "admin";

    protected override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseSharedClaimTables(); // maps claim and claim_component, never migrates them
        modelBuilder.Entity<Notification>().HasOne<Claim>().WithMany()
            .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ClaimCategory> ClaimCategories => Set<ClaimCategory>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<DocumentRule> DocumentRules => Set<DocumentRule>();
    public DbSet<RoutingRule> RoutingRules => Set<RoutingRule>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DeliveryAttempt> DeliveryAttempts => Set<DeliveryAttempt>();
}
