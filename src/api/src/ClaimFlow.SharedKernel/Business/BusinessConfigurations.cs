using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.SharedKernel.Business;

internal static class StatusColumns
{
    /// <summary>A check constraint that only accepts the enum's names, as stored text.</summary>
    public static string In<TEnum>(string column) where TEnum : struct, Enum =>
        $"{column} IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(n => $"'{n}'"))})";
}

public sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> claim)
    {
        claim.ToTable("claim", BusinessDbContext.SchemaName, t =>
        {
            t.HasCheckConstraint("ck_claim_status", StatusColumns.In<ClaimStatus>("status"));
            t.HasCheckConstraint("ck_claim_awaiting_from",
                "(status = 'AwaitingInformation') = (awaiting_from IS NOT NULL)");
            t.HasCheckConstraint("ck_claim_reference", "reference ~ '^AMN-[0-9]{4}-[0-9]{6}$'");
        });
        claim.Property(c => c.Status).HasConversion<string>();
        claim.Property(c => c.AwaitingFrom).HasConversion<string>();
        claim.Property(c => c.Version).IsRowVersion();
        claim.HasIndex(c => c.Reference).IsUnique();
        claim.HasIndex(c => c.CustomerId);
        claim.HasIndex(c => c.PolicyId);
        claim.HasMany(c => c.Components).WithOne().HasForeignKey(c => c.ClaimId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ClaimComponentConfiguration : IEntityTypeConfiguration<ClaimComponent>
{
    public void Configure(EntityTypeBuilder<ClaimComponent> component)
    {
        component.ToTable("claim_component", BusinessDbContext.SchemaName, t =>
        {
            t.HasCheckConstraint("ck_claim_component_status", StatusColumns.In<ComponentStatus>("status"));
            t.HasCheckConstraint("ck_claim_component_awaiting_from",
                "(status = 'AwaitingInformation') = (awaiting_from IS NOT NULL)");
        });
        component.Property(c => c.Status).HasConversion<string>();
        component.Property(c => c.AwaitingFrom).HasConversion<string>();
        component.Property(c => c.Version).IsRowVersion();
        // One component per category per claim (T2 confirms a list of distinct categories).
        component.HasIndex(c => new { c.ClaimId, c.CategoryCode }).IsUnique();
    }
}

public sealed class ClaimAuditEntryConfiguration : IEntityTypeConfiguration<ClaimAuditEntry>
{
    public void Configure(EntityTypeBuilder<ClaimAuditEntry> entry)
    {
        entry.ToTable("claim_audit_entry", BusinessDbContext.SchemaName);
        // Restrict: a claim with history can never be deleted. Drafts have no transitions yet,
        // so T2's expiry job (D6 of add-incident-draft-and-classification) can still delete them.
        entry.HasOne<Claim>().WithMany().HasForeignKey(e => e.ClaimId).OnDelete(DeleteBehavior.Restrict);
        entry.HasOne<ClaimComponent>().WithMany().HasForeignKey(e => e.ComponentId).OnDelete(DeleteBehavior.Restrict);
        entry.HasIndex(e => new { e.ClaimId, e.OccurredAt });
    }
}

public sealed class OutboxEventConfiguration : IEntityTypeConfiguration<OutboxEvent>
{
    public void Configure(EntityTypeBuilder<OutboxEvent> outbox)
    {
        outbox.ToTable("outbox_event", BusinessDbContext.SchemaName);
        outbox.Property(e => e.Payload).HasColumnType("jsonb");
        // The dispatcher (task 2.6) only scans what is still unpublished.
        outbox.HasIndex(e => e.NextAttemptAt).HasFilter("published_at IS NULL");
    }
}

public sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedEvent> processed)
    {
        processed.ToTable("processed_event", BusinessDbContext.SchemaName);
        processed.HasKey(e => new { e.EventId, e.Consumer });
    }
}

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> record)
    {
        record.ToTable("idempotency_record", BusinessDbContext.SchemaName);
        record.HasKey(r => new { r.Caller, r.Key });
        record.HasIndex(r => r.ExpiresAt);
    }
}
