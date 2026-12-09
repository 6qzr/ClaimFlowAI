using ClaimFlow.Modules.Documents.Persistence;
using ClaimFlow.SharedKernel.Business;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>T3 task 1.1 (#16, built as T3 cover): the documents tables and their guards.</summary>
public sealed class DocumentsDatabaseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void The_five_tables_live_in_the_documents_schema()
    {
        var tables = Model().GetEntityTypes()
            .Where(e => !e.IsTableExcludedFromMigrations())
            .Select(e => $"{e.GetSchema()}.{e.GetTableName()}").Order();

        Assert.Equal(
            ["documents.checklist_item", "documents.claim_document", "documents.claim_submission",
             "documents.document_analysis", "documents.document_file"],
            tables);
    }

    [Fact]
    public void Nothing_is_deleted_by_cascade()
    {
        var keys = Model().GetEntityTypes()
            .Where(e => e.GetSchema() == DocumentsDbContext.SchemaName)
            .SelectMany(e => e.GetForeignKeys()).ToList();

        Assert.NotEmpty(keys);
        Assert.All(keys, k => Assert.Equal(DeleteBehavior.Restrict, k.DeleteBehavior));
    }

    [Fact]
    public void A_document_belongs_to_a_checklist_item_of_its_claim()
    {
        var toItem = Model().FindEntityType(typeof(ClaimDocument))!.GetForeignKeys()
            .Single(k => k.PrincipalEntityType.ClrType == typeof(ChecklistItem));

        Assert.Equal(["ClaimId", "DocumentType"], toItem.Properties.Select(p => p.Name));
    }

    [Fact]
    public void One_item_per_type_one_submission_per_claim_one_analysis_per_file()
    {
        var model = Model();

        Assert.Equal(["ClaimId", "DocumentType"], Key<ChecklistItem>(model));
        Assert.Equal(["ClaimId"], Key<ClaimSubmission>(model));
        Assert.Equal(["FileId"], Key<DocumentAnalysis>(model));
        Assert.True(model.FindEntityType(typeof(Claim))!.IsTableExcludedFromMigrations());
    }

    [Fact]
    public void Versions_and_storage_keys_are_unique()
    {
        var unique = Model().FindEntityType(typeof(DocumentFile))!.GetIndexes()
            .Where(i => i.IsUnique).Select(i => string.Join(",", i.Properties.Select(p => p.Name))).ToList();

        Assert.Contains("DocumentId,Version", unique);
        Assert.Contains("StorageKey", unique);
    }

    [Fact]
    public void The_database_guards_the_values()
    {
        var checks = Model().GetEntityTypes().SelectMany(e => e.GetCheckConstraints()).Select(c => c.Name).ToHashSet();

        Assert.Superset(new HashSet<string?>
        {
            "ck_checklist_item_files", "ck_claim_document_status", "ck_claim_document_reason",
            "ck_document_file_content_type", "ck_document_file_sha256", "ck_claim_submission_exception",
        }, checks);
    }

    private static string[] Key<T>(IModel model) =>
        model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray();

    /// <summary>The design-time model, the one <c>dotnet ef</c> builds migrations from.</summary>
    private IModel Model()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<DocumentsDbContext>().GetService<IDesignTimeModel>().Model;
    }
}
