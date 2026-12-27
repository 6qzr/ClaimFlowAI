using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class StaffSessionConfiguration
    : IEntityTypeConfiguration<StaffSession>
{
    public void Configure(
        EntityTypeBuilder<StaffSession> builder)
    {
        builder.ToTable("staff_sessions");

        builder.HasKey(s => s.TokenHash);

        builder.Property(s => s.TokenHash).HasMaxLength(64).IsRequired();

        builder.HasIndex(s => s.StaffUserId);

        builder.HasIndex(s => s.ExpiresAt);

        builder.HasOne<StaffUser>()
            .WithMany()
            .HasForeignKey(s => s.StaffUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}