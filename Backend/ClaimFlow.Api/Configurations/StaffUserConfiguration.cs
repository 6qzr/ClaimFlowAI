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
    }
}
