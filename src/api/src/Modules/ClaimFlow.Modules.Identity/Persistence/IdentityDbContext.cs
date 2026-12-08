using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Identity.Persistence;

/// <summary>T1's tables, all in the <c>identity</c> schema.</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "identity";

    protected override string Schema => SchemaName;

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleOwner> VehicleOwners => Set<VehicleOwner>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<PolicyVersion> PolicyVersions => Set<PolicyVersion>();
    public DbSet<PolicyVersionDriver> PolicyVersionDrivers => Set<PolicyVersionDriver>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<VerifiedSession> VerifiedSessions => Set<VerifiedSession>();
}
