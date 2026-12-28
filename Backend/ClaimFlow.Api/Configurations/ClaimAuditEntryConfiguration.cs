using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ClaimAuditEntryConfiguration
    : IEntityTypeConfiguration<ClaimAuditEntry>
{
    public void Configure(
        EntityTypeBuilder<ClaimAuditEntry> builder)
    {
        // Primary key
        builder.HasKey(a => a.Id);

        // Store workflow statuses as text
        builder.Property(a => a.PreviousClaimStatus).HasConversion<string>();
            

        builder.Property(a => a.NewClaimStatus).HasConversion<string>();
            

        builder.Property(a => a.PreviousComponentStatus).HasConversion<string>();
            

        builder.Property(a => a.NewComponentStatus).HasConversion<string>();
            

        // Required audit information
        builder.Property(a => a.ActorRole)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(a => a.Action)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(a => a.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        // Link the audit entry to the claim
        builder.HasOne<Claim>()
            .WithMany()
            .HasForeignKey(a => a.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);

        // Link the audit entry to an optional component
        builder.HasOne<ClaimComponent>()
            .WithMany()
            .HasForeignKey(a => a.ComponentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Link the audit entry to the staff member
        builder.HasOne<StaffUser>()
            .WithMany()
            .HasForeignKey(a => a.ActorStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Support reading the claim audit history
        builder.HasIndex(a => new
        {
            a.ClaimId,
            a.CreatedAt
        });
    }
}