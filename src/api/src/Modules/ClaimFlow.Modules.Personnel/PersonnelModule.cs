using ClaimFlow.Modules.Personnel.Endpoints;
using ClaimFlow.Modules.Personnel.Persistence;
using ClaimFlow.Modules.Personnel.Services;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Personnel;

/// <summary>T4: Personnel tracker, approvals, departmental workflow and MCP copilot.</summary>
public sealed class PersonnelModule : IModule
{
    public string Name => "Personnel";
    public string Owner => "T4";
    public string RoutePrefix => "personnel";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PersonnelDbContext>(
            configuration, PersonnelDbContext.SchemaName);

        services.AddSingleton<PersonnelTokenService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapQueueEndpoints();
    }
}
