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
        // Categories are switched off, never deleted
        builder.HasOne<ClaimCategory>().WithMany().HasForeignKey(r => r.CategoryCode).OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint("ck_checklist_rule_files", "min_files >= 1 AND max_files >= min_files"));
    }
}
