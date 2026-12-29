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
    public DbSet<ClaimCategory> ClaimCategories => Set<ClaimCategory>();
    public DbSet<ChecklistRule> ChecklistRules => Set<ChecklistRule>();
    public DbSet<RoutingRule> RoutingRules => Set<RoutingRule>();
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<DocumentFile> DocumentFiles => Set<DocumentFile>();
    public DbSet<ClaimSubmission> ClaimSubmissions => Set<ClaimSubmission>();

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
    public DbSet<ClaimAuditEntry> ClaimAuditEntries =>Set<ClaimAuditEntry>();
    public DbSet<ComponentDecision> ComponentDecisions=> Set<ComponentDecision>();
    public DbSet<StaffCredential> StaffCredentials=> Set<StaffCredential>();
    public DbSet<StaffSession> StaffSessions=> Set<StaffSession>();
    public DbSet<InformationRequest> InformationRequests=> Set<InformationRequest>();
    
    
    // T2: the parts of a claim the customer confirmed
    public DbSet<ClaimComponent> ClaimComponents => Set<ClaimComponent>();
    public DbSet<ComponentSuggestion> ComponentSuggestions => Set<ComponentSuggestion>();
    public DbSet<PolicyQuestion> PolicyQuestions => Set<PolicyQuestion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Loads every IEntityTypeConfiguration class in Configurations/.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimFlowContext).Assembly);

        // Needed for the "no overlapping policy dates" rule (see the AddIdentity migration).
        modelBuilder.HasPostgresExtension("btree_gist");

        // Numbers for claim references (BR-WF-01). Only PostgreSQL has sequences; the tests
        // run on SQLite.
        if (Database.IsNpgsql())
        {
            modelBuilder.HasSequence("claim_reference_seq");
        }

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

        // Category codes are the ones agreed with T2 (docs/design/t5-data-models.md)
        modelBuilder.Entity<ClaimCategory>().HasData(
            new ClaimCategory { Code = "own_vehicle_damage", Name = "Own vehicle damage" },
            new ClaimCategory { Code = "third_party_damage", Name = "Third-party damage" },
            new ClaimCategory { Code = "windscreen", Name = "Windscreen" },
            new ClaimCategory { Code = "fire", Name = "Fire" },
            new ClaimCategory { Code = "theft", Name = "Theft" },
            new ClaimCategory { Code = "flood", Name = "Flood" },
            new ClaimCategory { Code = "roadside_assistance", Name = "Roadside assistance" },
            new ClaimCategory { Code = "other_uncertain", Name = "Other / uncertain" });

        // BR-DOC-01 and BR-DOC-02. other_uncertain has none: a supervisor decides.
        modelBuilder.Entity<ChecklistRule>().HasData(
            new ChecklistRule { CategoryCode = "own_vehicle_damage", DocumentTypeCode = "police_report", MinFiles = 1, MaxFiles = 1, Alternative = "incident_report" },
            new ChecklistRule { CategoryCode = "own_vehicle_damage", DocumentTypeCode = "driving_licence", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "own_vehicle_damage", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "own_vehicle_damage", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
            new ChecklistRule { CategoryCode = "third_party_damage", DocumentTypeCode = "police_report", MinFiles = 1, MaxFiles = 1, Alternative = "incident_report" },
            new ChecklistRule { CategoryCode = "third_party_damage", DocumentTypeCode = "driving_licence", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "third_party_damage", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "third_party_damage", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
            new ChecklistRule { CategoryCode = "windscreen", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
            new ChecklistRule { CategoryCode = "windscreen", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "windscreen", DocumentTypeCode = "repair_estimate", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "fire", DocumentTypeCode = "incident_report", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "fire", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "fire", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
            new ChecklistRule { CategoryCode = "theft", DocumentTypeCode = "police_report", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "theft", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "flood", DocumentTypeCode = "incident_report", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "flood", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "flood", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
            new ChecklistRule { CategoryCode = "roadside_assistance", DocumentTypeCode = "service_receipt", MinFiles = 1, MaxFiles = 1 },
            new ChecklistRule { CategoryCode = "roadside_assistance", DocumentTypeCode = "vehicle_registration", MinFiles = 1, MaxFiles = 1 });

        // BR-WF-03
        modelBuilder.Entity<RoutingRule>().HasData(
            new RoutingRule { Code = "own_vehicle_damage", DepartmentCode = "vehicle_assessment" },
            new RoutingRule { Code = "windscreen", DepartmentCode = "vehicle_assessment" },
            new RoutingRule { Code = "fire", DepartmentCode = "vehicle_assessment" },
            new RoutingRule { Code = "flood", DepartmentCode = "vehicle_assessment" },
            new RoutingRule { Code = "third_party_damage", DepartmentCode = "third_party_review" },
            new RoutingRule { Code = "theft", DepartmentCode = "special_investigation" },
            new RoutingRule { Code = "suspicious_evidence", DepartmentCode = "special_investigation" },
            new RoutingRule { Code = "inconsistent_evidence", DepartmentCode = "special_investigation" },
            new RoutingRule { Code = "roadside_assistance", DepartmentCode = "roadside_service" },
            new RoutingRule { Code = "other_uncertain", DepartmentCode = "general_review" },
            new RoutingRule { Code = "policy_verification_pending", DepartmentCode = "general_review" });
    }
}
