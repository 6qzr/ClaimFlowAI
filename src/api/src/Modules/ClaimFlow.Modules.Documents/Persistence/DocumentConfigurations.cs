using ClaimFlow.SharedKernel.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Modules.Documents.Persistence;

internal static class Checks
{
    public static string In<TEnum>(string column) where TEnum : struct, Enum =>
        $"{column} IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(n => $"'{n}'"))})";

    public static string Code(string column) => $"{column} ~ '^[a-z][a-z0-9_]*$'";
}

// Delete rule: Restrict everywhere. Uploaded evidence is never removed as a side effect of
// deleting something else; anything that deletes documents must do it on purpose, in order.

internal sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> item)
    {
        item.ToTable("checklist_item", t =>
        {
            t.HasCheckConstraint("ck_checklist_item_document_type", Checks.Code("document_type"));
            t.HasCheckConstraint("ck_checklist_item_files", "min_files >= 0 AND max_files >= 1 AND max_files >= min_files");
        });
        item.HasKey(i => new { i.ClaimId, i.DocumentType }); // a shared document is asked once
        item.HasOne<Claim>().WithMany().HasForeignKey(i => i.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClaimDocumentConfiguration : IEntityTypeConfiguration<ClaimDocument>
{
    public void Configure(EntityTypeBuilder<ClaimDocument> document)
    {
        document.ToTable("claim_document", t =>
        {
            t.HasCheckConstraint("ck_claim_document_status", Checks.In<DocumentStatus>("status"));
            t.HasCheckConstraint("ck_claim_document_reason", "length(btrim(reason)) > 0");
            t.HasCheckConstraint("ck_claim_document_current_version", "current_version >= 1");
        });
        document.Property(d => d.Status).HasConversion<string>();
        // Uploads go to a checklist item of the same claim, so the claim is reached through it.
        document.HasOne<ChecklistItem>().WithMany()
            .HasForeignKey(d => new { d.ClaimId, d.DocumentType }).OnDelete(DeleteBehavior.Restrict);
        document.HasMany(d => d.Files).WithOne().HasForeignKey(f => f.DocumentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DocumentFileConfiguration : IEntityTypeConfiguration<DocumentFile>
{
    public void Configure(EntityTypeBuilder<DocumentFile> file)
    {
        file.ToTable("document_file", t =>
        {
            t.HasCheckConstraint("ck_document_file_version", "version >= 1");
            t.HasCheckConstraint("ck_document_file_content_type", "content_type IN ('application/pdf', 'image/jpeg', 'image/png')"); // BR-DOC-02
            t.HasCheckConstraint("ck_document_file_size", "size_bytes > 0");
            t.HasCheckConstraint("ck_document_file_sha256", "sha256 ~ '^[0-9a-f]{64}$'");
        });
        file.HasIndex(f => new { f.DocumentId, f.Version }).IsUnique();
        file.HasIndex(f => f.StorageKey).IsUnique();
    }
}

internal sealed class DocumentAnalysisConfiguration : IEntityTypeConfiguration<DocumentAnalysis>
{
    public void Configure(EntityTypeBuilder<DocumentAnalysis> analysis)
    {
        analysis.ToTable("document_analysis", t =>
        {
            t.HasCheckConstraint("ck_document_analysis_ai_status", Checks.In<AnalysisAiStatus>("ai_status"));
            t.HasCheckConstraint("ck_document_analysis_read_quality", "read_quality >= 0 AND read_quality <= 1");
        });
        analysis.HasKey(a => a.FileId); // one analysis per file version; a replacement is a new file
        analysis.Property(a => a.Fields).HasColumnType("jsonb");
        analysis.Property(a => a.AiStatus).HasConversion<string>();
        analysis.HasOne<DocumentFile>().WithOne().HasForeignKey<DocumentAnalysis>(a => a.FileId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClaimSubmissionConfiguration : IEntityTypeConfiguration<ClaimSubmission>
{
    public void Configure(EntityTypeBuilder<ClaimSubmission> submission)
    {
        submission.ToTable("claim_submission", t =>
            t.HasCheckConstraint("ck_claim_submission_exception", "exception_requested OR exception_reason IS NULL"));
        submission.HasKey(s => s.ClaimId); // a second submission of the same claim is impossible (D5)
        submission.HasOne<Claim>().WithOne().HasForeignKey<ClaimSubmission>(s => s.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }
}
