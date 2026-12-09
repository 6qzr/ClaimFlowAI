using ClaimFlow.Modules.Documents.Persistence;
using ClaimFlow.Modules.Documents.Storage;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClaimFlow.Modules.Documents;

/// <summary>T3: Document intelligence, completeness and claim receipt.</summary>
public sealed class DocumentsModule : IModule
{
    public string Name => "Documents";
    public string Owner => "T3";
    public string RoutePrefix => "documents";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<DocumentsDbContext>(configuration, DocumentsDbContext.SchemaName);

        // Files live in a private folder (design D2). Development falls back to a temp folder;
        // anywhere else the API refuses to start without Documents:StoragePath.
        services.AddOptions<DocumentStorageOptions>()
            .Bind(configuration.GetSection(DocumentStorageOptions.Section))
            .PostConfigure<IHostEnvironment>((o, env) =>
            {
                if (string.IsNullOrWhiteSpace(o.StoragePath) && env.IsDevelopment())
                    o.StoragePath = Path.Combine(Path.GetTempPath(), "claimflow-documents");
            })
            .Validate(o => !string.IsNullOrWhiteSpace(o.StoragePath), "Set Documents:StoragePath to a private folder.")
            .ValidateOnStart();
        services.AddSingleton<IDocumentStorage, LocalDocumentStorage>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // T3 maps endpoints here; routes are already prefixed with /api/documents.
    }
}
