using ClaimFlow.SharedKernel.Modules;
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
        // T4 registers this module's services here once its OpenSpec change is approved.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T4 maps endpoints here; routes are already prefixed with /api/personnel.
    }
}
