using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class StaffUserConfiguration : IEntityTypeConfiguration<StaffUser>
{
    public void Configure(EntityTypeBuilder<StaffUser> builder)
    {
        // Two staff users cannot share a username
        builder.HasIndex(u => u.Username).IsUnique();

        // A department officer must belong to a department that exists
        builder.HasOne<Department>().WithMany().HasForeignKey(u => u.DepartmentCode);

        // The database also enforces it: a department code is set only for department officers
        builder.ToTable(t => t.HasCheckConstraint("ck_staff_user_officer_department", "(role = 'department-officer') = (department_code IS NOT NULL)"));
    }
}
