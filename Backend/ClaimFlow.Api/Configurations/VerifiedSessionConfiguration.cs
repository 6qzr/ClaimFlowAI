using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class VerifiedSessionConfiguration : IEntityTypeConfiguration<VerifiedSession>
{
    public void Configure(EntityTypeBuilder<VerifiedSession> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_verified_session_role", "role IN ('customer-full', 'customer-policy-only')");
            t.HasCheckConstraint("ck_verified_session_scope", "num_nonnulls(customer_id, policy_id) = 1");
            t.HasCheckConstraint("ck_verified_session_verification", "verification_status IN ('verified', 'flagged', 'pending')");
        });
        
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}