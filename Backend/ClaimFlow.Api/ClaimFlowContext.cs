using ClaimFlow.Api.Data;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api;

// The one database context. Add a DbSet<T> for each table in Models/,
// then create a migration: dotnet ef migrations add <Name>
public class ClaimFlowContext(DbContextOptions<ClaimFlowContext> options) : DbContext(options)
{
    // T2: incident drafts
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<IncidentFact> IncidentFacts => Set<IncidentFact>();
    public DbSet<IncidentMessage> IncidentMessages => Set<IncidentMessage>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();

    // T1: identity, vehicles and policies
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleOwner> VehicleOwners => Set<VehicleOwner>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<PolicyVersion> PolicyVersions => Set<PolicyVersion>();
    public DbSet<PolicyVersionDriver> PolicyVersionDrivers => Set<PolicyVersionDriver>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<VerifiedSession> VerifiedSessions => Set<VerifiedSession>();

    // T4: personnel assignments
    public DbSet<ClaimAssignment> ClaimAssignments => Set<ClaimAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Loads every IEntityTypeConfiguration class in Configurations/.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimFlowContext).Assembly);

        // Needed for the "no overlapping policy dates" rule (see the AddIdentity migration).
        modelBuilder.HasPostgresExtension("btree_gist");

        // T1 demo data: customers, vehicles and policies (Data/IdentitySeed.cs).
        IdentitySeed.Apply(modelBuilder);

        // Store enums as text ("Draft", "Confirmed"), not numbers, so the data stays
        // readable in psql and reordering an enum can't change what old rows mean.
        modelBuilder.Entity<Claim>().Property(c => c.Status).HasConversion<string>();
        modelBuilder.Entity<IncidentFact>().Property(f => f.State).HasConversion<string>();
        modelBuilder.Entity<IncidentFact>().Property(f => f.Source).HasConversion<string>();
        modelBuilder.Entity<IncidentMessage>().Property(m => m.Author).HasConversion<string>();
        modelBuilder.Entity<ClaimDocument>().Property(d => d.Status).HasConversion<string>();

        // Starting values from docs/product/assumed-business-rules.md (ASSUMED v0.1)
        var date = new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

        modelBuilder.Entity<Setting>().HasData(
            new Setting { Key = "escalation.unassigned_working_days", Value = "1", UpdatedAt = date },
            new Setting { Key = "escalation.review_working_days", Value = "2", UpdatedAt = date },
            new Setting { Key = "info_request.max_days", Value = "14", UpdatedAt = date },
            new Setting { Key = "info_request.reminder_day", Value = "7", UpdatedAt = date },
            new Setting { Key = "notification.max_retries", Value = "3", UpdatedAt = date },
            new Setting { Key = "upload.max_file_mb", Value = "10", UpdatedAt = date },
            new Setting { Key = "upload.max_files_per_claim", Value = "25", UpdatedAt = date },
            new Setting { Key = "upload.allowed_types", Value = "pdf,jpeg,png", UpdatedAt = date },
            new Setting { Key = "calendar.working_days", Value = "sun,mon,tue,wed,thu", UpdatedAt = date },
            new Setting { Key = "classification.min_confidence", Value = "0.6", UpdatedAt = date });

        // Departments from BR-WF-03
        modelBuilder.Entity<Department>().HasData(
            new Department { Code = "vehicle_assessment", Name = "Vehicle assessment" },
            new Department { Code = "third_party_review", Name = "Third-party review" },
            new Department { Code = "special_investigation", Name = "Special investigation" },
            new Department { Code = "roadside_service", Name = "Roadside service" },
            new Department { Code = "general_review", Name = "General review" });
    }
}
