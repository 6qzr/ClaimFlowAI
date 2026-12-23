using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ClaimSubmissionConfiguration : IEntityTypeConfiguration<ClaimSubmission>
{
    public void Configure(EntityTypeBuilder<ClaimSubmission> builder)
    {
        builder.HasKey(s => s.ClaimId);
        // Restrict: a submitted claim is kept, so it can't be deleted by accident.
        builder.HasOne<Claim>().WithOne().HasForeignKey<ClaimSubmission>(s => s.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }
}
