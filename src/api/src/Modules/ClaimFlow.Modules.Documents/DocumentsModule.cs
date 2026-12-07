using ClaimFlow.SharedKernel.Modules;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Modules.Documents;

/// <summary>T3: Document intelligence, completeness and claim receipt.</summary>
public sealed class DocumentsModule : IModule
{
    public string Name => "Documents";
    public string Owner => "T3";
    public string RoutePrefix => "documents";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        // T3 registers this module's services here once its OpenSpec change is approved.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T3 maps endpoints here; routes are already prefixed with /api/documents.
    }
}
