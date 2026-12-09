using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Modules.Identity.Persistence;

// Constraints follow "Entities" in docs/design/t1-design-notes.md (PR #65).
// Check constraints use the snake_case column names the database sees.

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customer");
        builder.HasIndex(x => x.CivilId).IsUnique();
        builder.HasIndex(x => x.LicenceNumber).IsUnique();
        builder.HasData(Seed.Customers);
    }
}

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("company");
        builder.HasIndex(x => x.RegistrationNumber).IsUnique();
        builder.HasData(Seed.Companies);
    }
}

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("vehicle");
        builder.HasIndex(x => x.PlateNumber).IsUnique();
        builder.HasData(Seed.Vehicles);
    }
}

internal sealed class VehicleOwnerConfiguration : IEntityTypeConfiguration<VehicleOwner>
{
    public void Configure(EntityTypeBuilder<VehicleOwner> builder)
    {
        builder.ToTable("vehicle_owner", t => t.HasCheckConstraint(
            "ck_vehicle_owner_one_owner", "num_nonnulls(customer_id, company_id) = 1"));
        // One of the two owner columns is always null; NULLS NOT DISTINCT stops the same owner twice.
        builder.HasIndex(x => new { x.VehicleId, x.CustomerId, x.CompanyId }).IsUnique().AreNullsDistinct(false);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.VehicleOwners);
    }
}

internal sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("policy", t => t.HasCheckConstraint(
            "ck_policy_one_policyholder", "num_nonnulls(policyholder_customer_id, policyholder_company_id) = 1"));
        builder.HasIndex(x => x.PolicyNumber).IsUnique();
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.PolicyholderCustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.PolicyholderCompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.Policies);
    }
}

internal sealed class PolicyVersionConfiguration : IEntityTypeConfiguration<PolicyVersion>
{
    public void Configure(EntityTypeBuilder<PolicyVersion> builder)
    {
        builder.ToTable("policy_version", t =>
        {
            t.HasCheckConstraint("ck_policy_version_dates", "end_date >= start_date");
            t.HasCheckConstraint("ck_policy_version_status", "status IN ('active', 'superseded', 'lapsed')");
            t.HasCheckConstraint("ck_policy_version_product_code", "product_code ~ '^[a-z][a-z0-9_]*$'");
            t.HasCheckConstraint("ck_policy_version_insured_value", "insured_value > 0");
        });
        // OMR has three decimals (business rules, locale).
        builder.Property(x => x.InsuredValue).HasPrecision(12, 3);
        builder.HasIndex(x => new { x.PolicyId, x.VersionNumber }).IsUnique();
        // No overlapping dates per policy: an exclusion constraint added by hand in the migration (btree_gist).
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.PolicyVersions);
    }
}

internal sealed class PolicyVersionDriverConfiguration : IEntityTypeConfiguration<PolicyVersionDriver>
{
    public void Configure(EntityTypeBuilder<PolicyVersionDriver> builder)
    {
        builder.ToTable("policy_version_driver");
        builder.HasIndex(x => new { x.PolicyVersionId, x.CustomerId }).IsUnique();
        builder.HasOne<PolicyVersion>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(Seed.PolicyVersionDrivers);
    }
}

internal sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> builder)
    {
        builder.ToTable("otp_challenge", t =>
        {
            t.HasCheckConstraint("ck_otp_challenge_method", "method IN ('A', 'B')");
            t.HasCheckConstraint("ck_otp_challenge_status", "status IN ('pending', 'verified', 'expired', 'cancelled')");
            t.HasCheckConstraint("ck_otp_challenge_target", "num_nonnulls(customer_id, policy_id) = 1");
            t.HasCheckConstraint("ck_otp_challenge_attempts", "attempts BETWEEN 0 AND 3");
        });
        // Counts codes sent to one mobile in the last 15 minutes (BR-ID-03).
        builder.HasIndex(x => new { x.Mobile, x.CreatedAt });
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VerifiedSessionConfiguration : IEntityTypeConfiguration<VerifiedSession>
{
    public void Configure(EntityTypeBuilder<VerifiedSession> builder)
    {
        builder.ToTable("verified_session", t =>
        {
            t.HasCheckConstraint("ck_verified_session_role", "role IN ('customer-full', 'customer-policy-only')");
            // A full session is scoped to a customer, a policy-only session to a policy (BR-ID-01, BR-ID-02).
            t.HasCheckConstraint("ck_verified_session_scope",
                "(role = 'customer-full' AND customer_id IS NOT NULL AND policy_id IS NULL) OR " +
                "(role = 'customer-policy-only' AND policy_id IS NOT NULL AND customer_id IS NULL)");
            t.HasCheckConstraint("ck_verified_session_verification",
                "verification_status IN ('verified', 'flagged', 'pending')");
        });
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
    }
}
