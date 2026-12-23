using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ClaimComponentConfiguration : IEntityTypeConfiguration<ClaimComponent>
{
    public void Configure(EntityTypeBuilder<ClaimComponent> builder)
    {
        // T5's category. Restrict: categories are switched off, never deleted, and old claims keep theirs.
        builder.HasOne<ClaimCategory>().WithMany().HasForeignKey(c => c.CategoryCode).OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.Status).HasConversion<string>();
    }
}
