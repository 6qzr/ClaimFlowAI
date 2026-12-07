using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.SharedKernel.Modules;

/// <summary>
/// One trainee's vertical slice of the API. A module registers its own services and maps
/// its endpoints under <c>/api/{RoutePrefix}</c>. Modules talk to each other only through
/// published contracts, never through each other's internals.
/// </summary>
public interface IModule
{
    /// <summary>Display name, also used as the OpenAPI tag.</summary>
    string Name { get; }

    /// <summary>Owning trainee (T1–T5), so every route can be traced to a person.</summary>
    string Owner { get; }

    /// <summary>URL segment after <c>/api/</c>, unique per module.</summary>
    string RoutePrefix { get; }

    void RegisterServices(IServiceCollection services, IConfiguration configuration);

    /// <summary>Maps endpoints onto a route group already scoped to this module's prefix.</summary>
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
