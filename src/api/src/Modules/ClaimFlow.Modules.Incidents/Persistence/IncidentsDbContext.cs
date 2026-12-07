using ClaimFlow.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Modules.Incidents.Persistence;

/// <summary>T2's tables, all in the <c>incidents</c> schema. DbSets arrive with the draft (Day 3).</summary>
public sealed class IncidentsDbContext(DbContextOptions<IncidentsDbContext> options) : ModuleDbContext(options)
{
    public const string SchemaName = "incidents";

    protected override string Schema => SchemaName;
}
