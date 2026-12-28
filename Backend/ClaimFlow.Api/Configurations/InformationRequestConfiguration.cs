using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class InformationRequestConfiguration
    : IEntityTypeConfiguration<InformationRequest>
{
    public void Configure(EntityTypeBuilder<InformationRequest> builder)
        
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Description)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(r => r.PreviousStatus)
            .HasConversion<string>();

        builder.Property(r => r.PreviousClaimStatus)
            .HasConversion<string>();

        builder.Property(r => r.Status)
            .HasConversion<string>();

        builder.HasOne<ClaimAssignment>()
            .WithMany()
            .HasForeignKey(r => r.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Prevent multiple pending requests per assignment.
        builder.HasIndex(r => r.AssignmentId)
            .IsUnique()
            .HasFilter("status = 'Pending'");

        builder.ToTable(t => t.HasCheckConstraint(
            "ck_information_request_status",
            "status IN ('Pending', 'Responded', 'Expired')"));
    }
}