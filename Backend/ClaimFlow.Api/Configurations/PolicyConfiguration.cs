using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        // Exactly one is filled: one is NULL and the other is not (works in Postgres and SQLite).
        builder.ToTable(t => t.HasCheckConstraint("ck_policy_one_policyholder", "(policyholder_customer_id IS NULL) <> (policyholder_company_id IS NULL)"));
        builder.HasIndex(x => x.PolicyNumber).IsUnique();
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.PolicyholderCustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.PolicyholderCompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}