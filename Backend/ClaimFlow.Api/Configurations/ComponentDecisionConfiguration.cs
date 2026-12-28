using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ComponentDecisionConfiguration
    : IEntityTypeConfiguration<ComponentDecision>
{
    public void Configure(EntityTypeBuilder<ComponentDecision> builder)
        
    {
        builder.HasKey(d => d.Id);

        // Store decisions using the shared component status enum.
        builder.Property(d => d.Decision)
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(d => d.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        // Link the decision to the component.
        builder.HasOne<ClaimComponent>()
            .WithMany()
            .HasForeignKey(d => d.ComponentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Link the decision to the department assignment.
        builder.HasOne<ClaimAssignment>()
            .WithMany()
            .HasForeignKey(d => d.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Only one final decision is permitted per component.
        builder.HasIndex(d => d.ComponentId)
            .IsUnique();

        // Only final business decisions can be recorded.
        builder.ToTable(t => t.HasCheckConstraint(
            "ck_component_decision_status",
            "decision IN ('Approved', 'Rejected')"));
    }
}