using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class ChecklistRuleConfiguration : IEntityTypeConfiguration<ChecklistRule>
{
    public void Configure(EntityTypeBuilder<ChecklistRule> builder)
    {
        // A category lists each document once
        builder.HasKey(r => new { r.CategoryCode, r.DocumentTypeCode });
        builder.HasOne<ClaimCategory>().WithMany().HasForeignKey(r => r.CategoryCode);
    }
}
