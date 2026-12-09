using ClaimFlow.SharedKernel.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Modules.Incidents.Persistence;

internal static class Checks
{
    /// <summary>Only the enum's names, stored as text.</summary>
    public static string In<TEnum>(string column) where TEnum : struct, Enum =>
        $"{column} IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(n => $"'{n}'"))})";

    public static string SnakeCase(string column) => $"{column} ~ '^[a-z][a-z0-9_]*$'";

    public static string Probability(string column) => $"{column} >= 0 AND {column} <= 1";
}

// Delete rule (T2, 8 Dec): Restrict everywhere a draft's own data is involved. Nothing disappears
// by itself; the expiry job (design D6) deletes facts, messages and suggestions, then the draft,
// then the Draft claim, in that order.

internal sealed class IncidentDraftConfiguration : IEntityTypeConfiguration<IncidentDraft>
{
    public void Configure(EntityTypeBuilder<IncidentDraft> draft)
    {
        draft.ToTable("incident_draft");
        draft.HasKey(d => d.ClaimId);
        draft.HasOne<Claim>().WithOne().HasForeignKey<IncidentDraft>(d => d.ClaimId).OnDelete(DeleteBehavior.Restrict);
        // Pointing at another claim must not stop that claim's own expiry, so the alert just clears.
        draft.HasOne<Claim>().WithMany().HasForeignKey(d => d.DuplicateOf).OnDelete(DeleteBehavior.SetNull);
        draft.HasIndex(d => d.LastActivityAt); // the expiry job scans by idle time
        draft.HasMany(d => d.Facts).WithOne().HasForeignKey(f => f.ClaimId).OnDelete(DeleteBehavior.Restrict);
        draft.HasMany(d => d.Messages).WithOne().HasForeignKey(m => m.ClaimId).OnDelete(DeleteBehavior.Restrict);
        draft.HasMany(d => d.Suggestions).WithOne().HasForeignKey(s => s.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IncidentFactConfiguration : IEntityTypeConfiguration<IncidentFact>
{
    public void Configure(EntityTypeBuilder<IncidentFact> fact)
    {
        fact.ToTable("incident_fact", t =>
        {
            t.HasCheckConstraint("ck_incident_fact_name", Checks.SnakeCase("name"));
            t.HasCheckConstraint("ck_incident_fact_state", Checks.In<FactState>("state"));
            t.HasCheckConstraint("ck_incident_fact_source", Checks.In<FactSource>("source"));
            t.HasCheckConstraint("ck_incident_fact_unknown", "(state = 'Unknown') = (value IS NULL)");
            t.HasCheckConstraint("ck_incident_fact_confidence", Checks.Probability("confidence"));
        });
        fact.HasKey(f => new { f.ClaimId, f.Name });
        fact.Property(f => f.State).HasConversion<string>();
        fact.Property(f => f.Source).HasConversion<string>();
    }
}

internal sealed class IncidentMessageConfiguration : IEntityTypeConfiguration<IncidentMessage>
{
    public void Configure(EntityTypeBuilder<IncidentMessage> message)
    {
        message.ToTable("incident_message", t =>
        {
            t.HasCheckConstraint("ck_incident_message_author", Checks.In<MessageAuthor>("author"));
            t.HasCheckConstraint("ck_incident_message_seq", "seq > 0");
        });
        message.HasKey(m => new { m.ClaimId, m.Seq });
        message.Property(m => m.Author).HasConversion<string>();
    }
}

internal sealed class ComponentSuggestionConfiguration : IEntityTypeConfiguration<ComponentSuggestion>
{
    public void Configure(EntityTypeBuilder<ComponentSuggestion> suggestion)
    {
        suggestion.ToTable("component_suggestion", t =>
        {
            t.HasCheckConstraint("ck_component_suggestion_category", Checks.SnakeCase("category"));
            t.HasCheckConstraint("ck_component_suggestion_confidence", Checks.Probability("confidence"));
            t.HasCheckConstraint("ck_component_suggestion_status", Checks.In<SuggestionStatus>("status"));
        });
        // The latest classification replaces the earlier one: one suggestion per category per draft.
        suggestion.HasKey(s => new { s.ClaimId, s.Category });
        suggestion.Property(s => s.Status).HasConversion<string>();
    }
}
