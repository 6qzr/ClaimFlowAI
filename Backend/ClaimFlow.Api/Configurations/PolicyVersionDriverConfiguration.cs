using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class PolicyVersionDriverConfiguration : IEntityTypeConfiguration<PolicyVersionDriver>
{
    public void Configure(EntityTypeBuilder<PolicyVersionDriver> builder)
    {
        builder.HasIndex(x => new { x.PolicyVersionId, x.CustomerId }).IsUnique();
        builder.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}