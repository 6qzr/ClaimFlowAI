using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class RoutingRuleConfiguration : IEntityTypeConfiguration<RoutingRule>
{
    public void Configure(EntityTypeBuilder<RoutingRule> builder)
    {
        // Departments are switched off, never deleted
        builder.HasOne<Department>().WithMany().HasForeignKey(r => r.DepartmentCode).OnDelete(DeleteBehavior.Restrict);
    }
}
