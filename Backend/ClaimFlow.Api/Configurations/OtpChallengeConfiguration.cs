using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_otp_challenge_method", "method IN ('A', 'B')");
            t.HasCheckConstraint("ck_otp_challenge_status", "status IN ('pending', 'verified', 'expired', 'cancelled')");
            // Exactly one is filled: one is NULL and the other is not (works in Postgres and SQLite).
            t.HasCheckConstraint("ck_otp_challenge_target", "(customer_id IS NULL) <> (policy_id IS NULL)");
            t.HasCheckConstraint("ck_otp_challenge_attempts", "attempts BETWEEN 0 AND 3");
        });

        builder.HasIndex(x => new { x.Mobile, x.CreatedAt });

        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}