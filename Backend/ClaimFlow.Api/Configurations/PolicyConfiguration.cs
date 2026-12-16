using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable(t => t.HasCheckConstraint("ck_policy_one_policyholder", "num_nonnulls(policyholder_customer_id, policyholder_company_id) = 1"));
        builder.HasIndex(x => x.PolicyNumber).IsUnique();
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.PolicyholderCustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.PolicyholderCompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}