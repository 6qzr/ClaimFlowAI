using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ComponentSuggestionConfiguration : IEntityTypeConfiguration<ComponentSuggestion>
{
    public void Configure(EntityTypeBuilder<ComponentSuggestion> builder)
    {
        builder.HasOne(s => s.Claim).WithMany().HasForeignKey(s => s.ClaimId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => new { s.ClaimId, s.CreatedAt });
        builder.Property(s => s.Description).HasMaxLength(4000);
        builder.Property(s => s.Model).HasMaxLength(100);
        builder.Property(s => s.Threshold).HasPrecision(3, 2);
        // The scores are always read and written together, so one JSON column is enough.
        builder.OwnsMany(s => s.Scores, scores =>
        {
            scores.ToJson();
            scores.Property(c => c.Confidence).HasPrecision(3, 2);
        });
    }
}
