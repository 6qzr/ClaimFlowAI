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
            // Exactly one is filled: one is NULL and the other is not (works in Postgres and SQLite).
            t.HasCheckConstraint("ck_verified_session_scope", "(customer_id IS NULL) <> (policy_id IS NULL)");
            t.HasCheckConstraint("ck_verified_session_verification", "verification_status IN ('verified', 'flagged', 'pending')");
        });
        
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}