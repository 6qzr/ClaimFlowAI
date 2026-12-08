using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Personnel.Persistence;

public sealed class PersonnelDbContext(
    DbContextOptions<PersonnelDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "personnel";

    protected override string Schema => SchemaName;
}
