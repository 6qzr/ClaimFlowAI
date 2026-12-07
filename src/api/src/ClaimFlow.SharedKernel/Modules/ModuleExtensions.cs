using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.SharedKernel.Modules;

public static class ModuleExtensions
{
    /// <summary>Registers each module's services and the module itself, so it can be mapped later.</summary>
    public static IServiceCollection AddModules(
        this IServiceCollection services, IConfiguration configuration, params IModule[] modules)
    {
        foreach (var module in modules)
        {
            module.RegisterServices(services, configuration);
            services.AddSingleton(module);
        }

        return services;
    }

    /// <summary>Gives every registered module its own <c>/api/{prefix}</c> route group.</summary>
    public static IEndpointRouteBuilder MapModules(this IEndpointRouteBuilder endpoints)
    {
        foreach (var module in endpoints.ServiceProvider.GetServices<IModule>())
        {
            var group = endpoints.MapGroup($"/api/{module.RoutePrefix}").WithTags(module.Name);
            module.MapEndpoints(group);
        }

        return endpoints;
    }
}
