using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Modules.Administration.Persistence;

// Table names and constraints follow "Types and constraints" in docs/design/t5-data-models.md.

internal static class Checks
{
    public const string SnakeCaseCode = "code ~ '^[a-z][a-z0-9_]*$'";
}

internal abstract class CodedConfiguration<T>(string table, T[] seed) : IEntityTypeConfiguration<T>
    where T : CodedEntity
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.ToTable(table, t => t.HasCheckConstraint($"ck_{table}_code", Checks.SnakeCaseCode));
        builder.HasKey(x => x.Code);
        builder.HasData(seed);
    }
}

internal sealed class DepartmentConfiguration() : CodedConfiguration<Department>("department", Seed.Departments);

internal sealed class ProductConfiguration() : CodedConfiguration<Product>("product", Seed.Products);

internal sealed class ClaimCategoryConfiguration() : CodedConfiguration<ClaimCategory>("claim_category", Seed.Categories);

internal sealed class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> builder)
    {
        builder.ToTable("document_type", t => t.HasCheckConstraint("ck_document_type_code", Checks.SnakeCaseCode));
        builder.HasKey(x => x.Code);
        builder.HasData(Seed.DocumentTypes);
    }
}

internal sealed class DocumentRuleConfiguration : IEntityTypeConfiguration<DocumentRule>
{
    public void Configure(EntityTypeBuilder<DocumentRule> builder)
    {
        builder.ToTable("document_rule", t => t.HasCheckConstraint(
            "ck_document_rule_files", "min_files > 0 AND min_files <= max_files"));
        builder.HasKey(x => new { x.CategoryCode, x.DocumentTypeCode });
        builder.HasOne<ClaimCategory>().WithMany().HasForeignKey(x => x.CategoryCode).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DocumentType>().WithMany().HasForeignKey(x => x.DocumentTypeCode).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.DocumentRules);
    }
}

internal sealed class RoutingRuleConfiguration : IEntityTypeConfiguration<RoutingRule>
{
    public void Configure(EntityTypeBuilder<RoutingRule> builder)
    {
        builder.ToTable("routing_rule", t => t.HasCheckConstraint(
            "ck_routing_rule_target", "num_nonnulls(category_code, flag) = 1"));
        // PostgreSQL treats NULLs as distinct, so these are "unique when set".
        builder.HasIndex(x => x.CategoryCode).IsUnique();
        builder.HasIndex(x => x.Flag).IsUnique();
        builder.HasOne<ClaimCategory>().WithMany().HasForeignKey(x => x.CategoryCode);
        builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentCode).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.RoutingRules);
    }
}

internal sealed class StaffUserConfiguration : IEntityTypeConfiguration<StaffUser>
{
    public void Configure(EntityTypeBuilder<StaffUser> builder)
    {
        builder.ToTable("staff_user", t =>
        {
            t.HasCheckConstraint("ck_staff_user_role",
                "role IN ('supervisor', 'senior-supervisor', 'department-officer', 'administrator', 'management-viewer')");
            t.HasCheckConstraint("ck_staff_user_department",
                "(role = 'department-officer') = (department_code IS NOT NULL)");
        });
        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentCode);
    }
}

internal sealed class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("setting");
        builder.HasKey(x => x.Key);
        builder.HasData(Seed.Settings);
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notification", t => t.HasCheckConstraint(
            "ck_notification_status", "status IN ('pending', 'delivered', 'failed')"));
        // BR-NOT-02: a repeated event cannot create a second message for the same recipient.
        builder.HasIndex(x => new { x.EventId, x.RecipientId }).IsUnique();
        builder.HasIndex(x => new { x.RecipientId, x.CreatedAt });
    }
}

internal sealed class DeliveryAttemptConfiguration : IEntityTypeConfiguration<DeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<DeliveryAttempt> builder)
    {
        builder.ToTable("delivery_attempt", t =>
        {
            t.HasCheckConstraint("ck_delivery_attempt_attempt_no", "attempt_no >= 1");
            t.HasCheckConstraint("ck_delivery_attempt_outcome", "outcome IN ('delivered', 'failed')");
        });
        builder.HasIndex(x => new { x.NotificationId, x.AttemptNo }).IsUnique();
        builder.HasOne<Notification>().WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.Restrict);
    }
}
