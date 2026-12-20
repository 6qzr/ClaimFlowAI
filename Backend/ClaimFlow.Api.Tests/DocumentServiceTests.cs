using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Runs the upload against a real (in-memory SQLite) database and a temporary storage folder.
public class DocumentServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly Guid claimId;

    private static readonly byte[] Pdf = [.. "%PDF-1.7 synthetic test file"u8];

    public DocumentServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();

        var now = DateTimeOffset.UtcNow;
        var claim = new Claim { Status = ClaimStatus.Draft, ReporterId = "customer-a", CreatedAt = now, LastActivityAt = now };
        db.Claims.Add(claim);
        db.SaveChanges();
        claimId = claim.Id;
    }

    public void Dispose()
    {
        connection.Dispose();
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private DocumentService ServiceFor(string customerId) =>
        new(new DocumentRepository(NewContext()), new LocalDocumentStorage(folder), new FixedCustomer(customerId));

    private record FixedCustomer(string Id) : ICurrentCustomer;

    private int StoredFileCount() => Directory.Exists(folder) ? Directory.GetFiles(folder).Length : 0;

    [Fact]
    public async Task Upload_stores_version_one_waiting_for_the_check()
    {
        var result = await ServiceFor("customer-a").UploadAsync(claimId, "police_report", "تقرير الشرطة.pdf", new MemoryStream(Pdf));

        var document = result!.Document!;
        Assert.Equal("police_report", document.DocumentTypeCode);
        Assert.Equal(1, document.CurrentVersion);
        Assert.Equal("ManualVerificationPending", document.Status);
        Assert.Equal("تقرير الشرطة.pdf", document.CurrentFile.OriginalName);
        Assert.Equal("application/pdf", document.CurrentFile.ContentType);

        using var db = NewContext();
        var file = db.DocumentFiles.Single();
        Assert.Equal("customer-a", file.UploadedBy);
        Assert.NotEqual(file.OriginalName, file.StorageKey);
        Assert.Equal(1, StoredFileCount());
    }

    [Fact]
    public async Task Another_customers_claim_is_not_found()
    {
        var result = await ServiceFor("customer-b").UploadAsync(claimId, "police_report", "report.pdf", new MemoryStream(Pdf));

        Assert.Null(result);
        Assert.Equal(0, StoredFileCount());
    }

    [Fact]
    public async Task Refused_file_leaves_nothing_behind()
    {
        byte[] executable = [.. "MZ synthetic executable"u8];

        var result = await ServiceFor("customer-a").UploadAsync(claimId, "damage_photo", "photo.jpg", new MemoryStream(executable));

        Assert.Equal("unsupported_file_type", result!.ErrorCode);
        using var db = NewContext();
        Assert.Empty(db.ClaimDocuments);
        Assert.Equal(0, StoredFileCount());
    }

    [Fact]
    public async Task Path_in_file_name_is_dropped()
    {
        var result = await ServiceFor("customer-a").UploadAsync(claimId, "police_report", @"C:\Users\someone\report.pdf", new MemoryStream(Pdf));

        Assert.Equal("report.pdf", result!.Document!.CurrentFile.OriginalName);
    }
}
