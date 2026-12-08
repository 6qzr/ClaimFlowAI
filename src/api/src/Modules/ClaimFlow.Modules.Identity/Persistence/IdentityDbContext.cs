using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Identity.Persistence;

/// <summary>T1's tables, all in the <c>identity</c> schema.</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "identity";

    protected override string Schema => SchemaName;
}
