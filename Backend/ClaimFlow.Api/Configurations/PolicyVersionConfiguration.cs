using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class PolicyVersionConfiguration : IEntityTypeConfiguration<PolicyVersion>
{
    public void Configure(EntityTypeBuilder<PolicyVersion> builder)
    {
        builder.ToTable(t =>
        {
            // A version cannot end before it starts.
            t.HasCheckConstraint("ck_policy_version_dates", "end_date >= start_date");
            // The only allowed states (BR-POL-01).
            t.HasCheckConstraint("ck_policy_version_status", "status IN ('active', 'superseded', 'lapsed')");
        });

        // Money in OMR has 3 decimals (1 rial = 1000 baisa).
        builder.Property(x => x.InsuredValue).HasPrecision(12, 3);

        // Version numbers are unique inside one policy: 1, 2, 3...
        builder.HasIndex(x => new { x.PolicyId, x.VersionNumber }).IsUnique();

        // "No overlapping dates" is added by hand in the AddIdentity migration (EF can't write it).

        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
    }
}
