using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ClaimAssignmentConfiguration
    : IEntityTypeConfiguration<ClaimAssignment>
{
    public void Configure(
        EntityTypeBuilder<ClaimAssignment> builder)
    {
        // Primary key
        builder.HasKey(a => a.Id);

        // Store enums as text instead of numbers
        builder.Property(a => a.AssignmentType)
            .HasConversion<string>();

        builder.Property(a => a.Status)
            .HasConversion<string>();

        // Each assignment belongs to an existing claim
        builder.HasOne<Claim>()
            .WithMany()
            .HasForeignKey(a => a.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);

        // Link the assignment to an existing staff user
        builder.HasOne<StaffUser>()
        .WithMany()
        .HasForeignKey(a => a.AssignedUserId)
        .OnDelete(DeleteBehavior.Restrict);

        // Link the assignment to an existing department
        builder.HasOne<Department>()
        .WithMany()
        .HasForeignKey(a => a.DepartmentCode)
        .OnDelete(DeleteBehavior.Restrict);

        // Prevent two open supervisor assignments
        // for the same claim
        builder.HasIndex(a => a.ClaimId)
            .IsUnique()
            .HasFilter(
                "assignment_type = 'Supervisor' " +
                "AND status IN ('Pending', 'Active')");

        // Prevent two open department assignments
        // for the same component
        builder.HasIndex(a => a.ComponentId)
            .IsUnique()
            .HasFilter(
                "assignment_type = 'Department' " +
                "AND status IN ('Pending', 'Active')");

        // Check the required assignment fields
        builder.ToTable(t => t.HasCheckConstraint(
            "ck_claim_assignment_type",
            "(assignment_type = 'Supervisor' " +
            "AND component_id IS NULL) OR " +
            "(assignment_type = 'Department' " +
            "AND component_id IS NOT NULL " +
            "AND department_code IS NOT NULL)"));
    }
}