using ClaimFlow.SharedKernel.Modules;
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
        // T5 registers this module's services here once its OpenSpec change is approved.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T5 maps endpoints here; routes are already prefixed with /api/admin.
    }
}
