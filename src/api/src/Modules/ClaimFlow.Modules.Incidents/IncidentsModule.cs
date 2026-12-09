using ClaimFlow.Modules.Incidents.Endpoints;
using ClaimFlow.Modules.Incidents.Persistence;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Incidents;

/// <summary>T2: Incident conversation, claim classification and draft.</summary>
public sealed class IncidentsModule : IModule
{
    public string Name => "Incidents";
    public string Owner => "T2";
    public string RoutePrefix => "incidents";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IncidentsDbContext>(configuration, IncidentsDbContext.SchemaName);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDraftEndpoints(); // /api/incidents/drafts
    }
}
