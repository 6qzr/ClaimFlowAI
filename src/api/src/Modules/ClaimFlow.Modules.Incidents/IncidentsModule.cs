using ClaimFlow.SharedKernel.Modules;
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
        // T2 registers this module's services here once its OpenSpec change is approved.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T2 maps endpoints here; routes are already prefixed with /api/incidents.
    }
}
