using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api;

// The one database context. Add a DbSet<T> for each table in Models/,
// then create a migration: dotnet ef migrations add <Name>
public class ClaimFlowContext(DbContextOptions<ClaimFlowContext> options) : DbContext(options)
{
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Starting values from docs/product/assumed-business-rules.md (ASSUMED v0.1)
        var seededAt = new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);
        Setting Seed(string key, string value) => new() { Key = key, Value = value, UpdatedAt = seededAt };

        modelBuilder.Entity<Setting>().HasData(
            Seed("escalation.unassigned_working_days", "1"),
            Seed("escalation.review_working_days", "2"),
            Seed("info_request.max_days", "14"),
            Seed("info_request.reminder_day", "7"),
            Seed("notification.max_retries", "3"),
            Seed("upload.max_file_mb", "10"),
            Seed("upload.max_files_per_claim", "25"),
            Seed("upload.allowed_types", "pdf,jpeg,png"),
            Seed("calendar.working_days", "sun,mon,tue,wed,thu"),
            Seed("classification.min_confidence", "0.6"));
    }
}
