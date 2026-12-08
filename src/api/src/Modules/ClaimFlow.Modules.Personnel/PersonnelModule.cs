using ClaimFlow.Modules.Personnel.Endpoints;
using ClaimFlow.Modules.Personnel.Persistence;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Personnel;

public sealed class PersonnelModule : IModule
{
    public string Name => "Personnel";
    public string Owner => "T4";
    public string RoutePrefix => "personnel";

    public void RegisterServices(
        IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<PersonnelDbContext>(
            configuration,
            PersonnelDbContext.SchemaName);
    }

    public void MapEndpoints(
        IEndpointRouteBuilder endpoints)
    {
        endpoints.MapQueueEndpoints();
    }
}
