using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Configurations;

public class StaffCredentialConfiguration
    : IEntityTypeConfiguration<StaffCredential>
{
    public void Configure(
        EntityTypeBuilder<StaffCredential> builder)
    {
        builder.ToTable("staff_credentials");

        builder.HasKey(c => c.StaffUserId);

        builder.Property(c => c.StaffUserId).ValueGeneratedNever();        

        builder.Property(c => c.PasswordHash).IsRequired();  

        builder.HasOne<StaffUser>()
            .WithOne()
            .HasForeignKey<StaffCredential>(c => c.StaffUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}