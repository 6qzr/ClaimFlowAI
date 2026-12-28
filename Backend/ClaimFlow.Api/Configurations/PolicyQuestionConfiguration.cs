using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class PolicyQuestionConfiguration : IEntityTypeConfiguration<PolicyQuestion>
{
    public void Configure(EntityTypeBuilder<PolicyQuestion> builder)
    {
        builder.HasOne<Policy>().WithMany().HasForeignKey(q => q.PolicyId);
        builder.HasIndex(q => new { q.Subject, q.AskedAt });
        builder.Property(q => q.Subject).HasMaxLength(100);
        builder.Property(q => q.Question).HasMaxLength(500);
        builder.Property(q => q.Status).HasMaxLength(20);
        builder.Property(q => q.Answer).HasMaxLength(4000);
        builder.Property(q => q.Model).HasMaxLength(100);
    }
}
