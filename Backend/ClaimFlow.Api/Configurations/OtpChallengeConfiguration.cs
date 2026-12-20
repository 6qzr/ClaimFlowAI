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
            t.HasCheckConstraint("ck_otp_challenge_target", "num_nonnulls(customer_id, policy_id) = 1");
            t.HasCheckConstraint("ck_otp_challenge_attempts", "attempts BETWEEN 0 AND 3");
        });

        builder.HasIndex(x => new { x.Mobile, x.CreatedAt });

        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}