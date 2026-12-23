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

    // A signed-in customer without a database session. Option A by default (no PolicyId).
    private record FixedCustomer(string Id, Guid? PolicyId = null) : ICurrentCustomer
    {
        public Task<bool> CanSeePolicyAsync(Guid policyId) => Task.FromResult(policyId == PolicyId);
        public Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate) => Task.FromResult<string?>(null);
    }

    // A real repository whose save always fails, to check what is left in the storage folder.
    private class FailingSaveRepository(ClaimFlowContext db) : IDocumentRepository
    {
        private readonly DocumentRepository inner = new(db);

        public Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId) => inner.FindOwnClaimAsync(claimId, reporterId);

        public Task<ClaimDocument?> FindOwnDocumentAsync(Guid documentId, string reporterId) => inner.FindOwnDocumentAsync(documentId, reporterId);

        public Task<List<ClaimDocument>> GetForClaimAsync(Guid claimId) => inner.GetForClaimAsync(claimId);

        public void Add(ClaimDocument document) => inner.Add(document);

        public Task SaveChangesAsync() => throw new DbUpdateException("synthetic failure");
    }

    private async Task<Guid> UploadAsync(string documentTypeCode, string fileName = "file.pdf")
    {
        var result = await ServiceFor("customer-a").UploadAsync(claimId, documentTypeCode, fileName, new MemoryStream(Pdf));
        return result!.Document!.Id;
    }

    private int StoredFileCount() => Directory.Exists(folder) ? Directory.GetFiles(folder).Length : 0;

    [Fact]
    public async Task Upload_stores_version_one_and_the_mock_check_accepts_it()
    {
        var result = await ServiceFor("customer-a").UploadAsync(claimId, "police_report", "تقرير الشرطة.pdf", new MemoryStream(Pdf));

        var document = result!.Document!;
        Assert.Equal("police_report", document.DocumentTypeCode);
        Assert.Equal(1, document.CurrentVersion);
        Assert.Equal("AcceptedForIntake", document.Status);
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

    [Fact]
    public async Task Failed_database_save_removes_the_stored_file()
    {
        var service = new DocumentService(new FailingSaveRepository(NewContext()), new LocalDocumentStorage(folder), new FixedCustomer("customer-a"));

        await Assert.ThrowsAsync<DbUpdateException>(() => service.UploadAsync(claimId, "police_report", "report.pdf", new MemoryStream(Pdf)));

        Assert.Equal(0, StoredFileCount());
    }

    [Fact]
    public async Task Replacement_adds_the_next_version_and_is_checked_again()
    {
        var documentId = await UploadAsync("police_report");
        using (var db = NewContext())
        {
            var document = db.ClaimDocuments.Single();
            document.Status = DocumentStatus.NeedsReplacement;
            document.Reason = "The page is unreadable";
            db.SaveChanges();
        }

        var result = await ServiceFor("customer-a").ReplaceAsync(documentId, "clearer-report.pdf", new MemoryStream(Pdf));

        var replaced = result!.Document!;
        Assert.Equal(2, replaced.CurrentVersion);
        Assert.Equal("AcceptedForIntake", replaced.Status);
        Assert.Equal("clearer-report.pdf", replaced.CurrentFile.OriginalName);
        using var check = NewContext();
        Assert.Equal([1, 2], check.DocumentFiles.Select(f => f.Version).OrderBy(v => v).ToList());
        Assert.Equal(2, StoredFileCount());
    }

    [Fact]
    public async Task Another_customers_document_cannot_be_replaced()
    {
        var documentId = await UploadAsync("police_report");

        var result = await ServiceFor("customer-b").ReplaceAsync(documentId, "report.pdf", new MemoryStream(Pdf));

        Assert.Null(result);
        Assert.Equal(1, StoredFileCount());
    }

    [Fact]
    public async Task Checklist_combines_categories_and_lists_a_shared_document_once()
    {
        var items = (await ServiceFor("customer-a").GetChecklistAsync(claimId, ["windscreen", "theft"]))!.Items!;

        Assert.Equal(
            ["damage_photo", "police_report", "repair_estimate", "vehicle_registration"],
            items.Select(i => i.DocumentTypeCode).Order().ToList());
        var photos = items.Single(i => i.DocumentTypeCode == "damage_photo");
        Assert.Equal(2, photos.MinFiles);
        Assert.Equal(10, photos.MaxFiles);
    }

    [Fact]
    public async Task Checklist_shows_what_is_uploaded_and_what_is_still_missing()
    {
        await UploadAsync("police_report");
        await UploadAsync("damage_photo");

        var items = (await ServiceFor("customer-a").GetChecklistAsync(claimId, ["theft", "fire"]))!.Items!;

        Assert.True(items.Single(i => i.DocumentTypeCode == "police_report").Complete);
        var photos = items.Single(i => i.DocumentTypeCode == "damage_photo");
        Assert.Single(photos.Documents);
        Assert.False(photos.Complete);
        Assert.False(items.Single(i => i.DocumentTypeCode == "vehicle_registration").Complete);
    }

    [Fact]
    public async Task Document_that_needs_replacement_does_not_count()
    {
        await UploadAsync("police_report");
        using (var db = NewContext())
        {
            db.ClaimDocuments.Single().Status = DocumentStatus.NeedsReplacement;
            db.SaveChanges();
        }

        var items = (await ServiceFor("customer-a").GetChecklistAsync(claimId, ["theft"]))!.Items!;

        Assert.False(items.Single(i => i.DocumentTypeCode == "police_report").Complete);
    }

    [Fact]
    public async Task Unknown_category_is_refused()
    {
        var result = await ServiceFor("customer-a").GetChecklistAsync(claimId, ["theft", "spaceship"]);

        Assert.Equal("unknown_category", result!.ErrorCode);
    }

    [Fact]
    public async Task Checklist_of_another_customers_claim_is_not_found()
    {
        Assert.Null(await ServiceFor("customer-b").GetChecklistAsync(claimId, ["theft"]));
    }

    [Fact]
    public async Task Incident_report_completes_the_line_for_vehicle_damage()
    {
        await UploadAsync("incident_report");

        var items = (await ServiceFor("customer-a").GetChecklistAsync(claimId, ["own_vehicle_damage"]))!.Items!;

        var report = items.Single(i => i.DocumentTypeCode == "police_report");
        Assert.Equal("incident_report", report.Alternative);
        Assert.True(report.Complete);
    }

    [Fact]
    public async Task Theft_still_needs_the_police_report_itself()
    {
        await UploadAsync("incident_report");

        var items = (await ServiceFor("customer-a").GetChecklistAsync(claimId, ["own_vehicle_damage", "theft"]))!.Items!;

        var report = items.Single(i => i.DocumentTypeCode == "police_report");
        Assert.Null(report.Alternative);
        Assert.False(report.Complete);
    }

    [Fact]
    public async Task Other_uncertain_is_known_and_left_to_the_supervisor()
    {
        var result = await ServiceFor("customer-a").GetChecklistAsync(claimId, ["other_uncertain"]);

        Assert.Null(result!.ErrorCode);
        Assert.Empty(result.Items!);
    }

    [Fact]
    public async Task Replacement_that_loses_a_race_is_a_conflict_and_leaves_no_file()
    {
        var documentId = await UploadAsync("police_report");
        var service = new DocumentService(new FailingSaveRepository(NewContext()), new LocalDocumentStorage(folder), new FixedCustomer("customer-a"));

        var result = await service.ReplaceAsync(documentId, "report.pdf", new MemoryStream(Pdf));

        Assert.Equal(DocumentService.ReplacedAtTheSameTime, result!.ErrorCode);
        Assert.Equal(1, StoredFileCount());
    }

    [Theory]
    [InlineData("Blurry-Photo.jpg", "NeedsReplacement")]
    [InlineData("unclear-scan.pdf", "ManualVerificationPending")]
    [InlineData("registration.pdf", "AcceptedForIntake")]
    public async Task Mock_check_status_comes_from_the_file_name(string fileName, string status)
    {
        var result = await ServiceFor("customer-a").UploadAsync(claimId, "police_report", fileName, new MemoryStream(Pdf));

        Assert.Equal(status, result!.Document!.Status);
        Assert.False(string.IsNullOrEmpty(result.Document.Reason));
    }

    [Fact]
    public async Task Claim_is_ready_when_every_checklist_line_is_complete()
    {
        await UploadAsync("police_report");
        await UploadAsync("vehicle_registration", "unclear-registration.pdf");

        var readiness = (await ServiceFor("customer-a").GetReadinessAsync(claimId, ["theft"]))!.Readiness!;

        Assert.True(readiness.Ready);
        Assert.Empty(readiness.Missing);
        Assert.Equal(1, readiness.PendingVerification);
    }

    [Fact]
    public async Task Readiness_lists_what_is_missing_and_what_needs_replacement()
    {
        await UploadAsync("police_report", "blurry-report.jpg");

        var readiness = (await ServiceFor("customer-a").GetReadinessAsync(claimId, ["theft"]))!.Readiness!;

        Assert.False(readiness.Ready);
        Assert.Equal(["police_report", "vehicle_registration"], readiness.Missing.Order().ToList());
        Assert.Equal(["police_report"], readiness.NeedsReplacement);
    }

    [Fact]
    public async Task Readiness_of_another_customers_claim_is_not_found()
    {
        Assert.Null(await ServiceFor("customer-b").GetReadinessAsync(claimId, ["theft"]));
    }
}
