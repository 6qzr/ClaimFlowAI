using ClaimFlow.Modules.Identity.Persistence;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Identity;

/// <summary>T1: Identity, vehicle and policy retrieval; RAG policy assistant.</summary>
public sealed class IdentityModule : IModule
{
    public string Name => "Identity";
    public string Owner => "T1";
    public string RoutePrefix => "identity";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityDbContext>(configuration, IdentityDbContext.SchemaName);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T1 maps endpoints here; routes are already prefixed with /api/identity.
    }
}
