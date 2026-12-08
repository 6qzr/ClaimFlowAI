using ClaimFlow.Modules.Administration.Endpoints;
using ClaimFlow.Modules.Administration.Persistence;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Administration;

/// <summary>T5: Administration, configuration, n8n automation, reporting and notifications.</summary>
public sealed class AdministrationModule : IModule
{
    public string Name => "Administration";
    public string Owner => "T5";
    public string RoutePrefix => "admin";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<AdministrationDbContext>(configuration, AdministrationDbContext.SchemaName);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapConfiguration();
    }
}
