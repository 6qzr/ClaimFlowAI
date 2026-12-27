using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

// Submits a claim against a real (in-memory SQLite) database. Only the reference number is
// faked: it comes from a PostgreSQL sequence, which SQLite doesn't have.
public class SubmissionServiceTests : IDisposable
{
    // 1 January 2027 in Oman, still 31 December 2026 in UTC.
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 21, 0, 0, TimeSpan.Zero);

    private static readonly SubmitClaimRequest NoException = new();

    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly Guid claimId;
    private long lastNumber = 122;

    public SubmissionServiceTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();

        var claim = new Claim { Status = ClaimStatus.Draft, ReporterId = "customer-a", CreatedAt = Now, LastActivityAt = Now };
        foreach (var name in IncidentService.FactNames)
        {
            claim.Facts.Add(new IncidentFact { Name = name, Value = "synthetic", State = FactState.Confirmed, Source = FactSource.Customer });
        }

        claim.Components.Add(new ClaimComponent { CategoryCode = "theft", Status = ComponentStatus.Confirmed, CreatedAt = Now });
        db.Claims.Add(claim);
        db.SaveChanges();
        claimId = claim.Id;
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private SubmissionService ServiceFor(string customerId, Func<Task>? beforeSave = null)
    {
        var db = NewContext();
        var customer = new FixedCustomer(customerId);
        // Submitting never touches the stored files, so no storage is needed.
        var documents = new DocumentService(new DocumentRepository(db), null!, customer);
        return new SubmissionService(
            new NumberedRepository(db, () => ++lastNumber, beforeSave), documents, customer, new FixedClock());
    }

    private class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private record FixedCustomer(string Id, Guid? PolicyId = null) : ICurrentCustomer
    {
        public Task<bool> CanSeePolicyAsync(Guid policyId) => Task.FromResult(policyId == PolicyId);

        public Task<string?> PolicyFlagOnAsync(Guid policyId, DateOnly incidentDate) => Task.FromResult<string?>(null);
    }

    // The real repository, with a counter for the sequence and a hook to run something just
    // before the save, such as a second click that gets there first.
    private class NumberedRepository(ClaimFlowContext db, Func<long> next, Func<Task>? beforeSave) : ISubmissionRepository
    {
        private readonly SubmissionRepository inner = new(db);

        public Task<Claim?> FindOwnClaimAsync(Guid claimId, string reporterId) => inner.FindOwnClaimAsync(claimId, reporterId);

        public Task<ClaimSubmission?> FindSubmissionAsync(Guid claimId) => inner.FindSubmissionAsync(claimId);

        public Task<long> NextReferenceNumberAsync() => Task.FromResult(next());

        public void Add(ClaimSubmission submission) => inner.Add(submission);

        public async Task<bool> TrySaveAsync(Guid claimId)
        {
            if (beforeSave != null)
            {
                await beforeSave();
            }

            return await inner.TrySaveAsync(claimId);
        }
    }

    private void AddDocuments(params string[] typeCodes)
    {
        using var db = NewContext();
        db.ClaimDocuments.AddRange(typeCodes.Select(code => new ClaimDocument
        {
            ClaimId = claimId,
            DocumentTypeCode = code,
            CurrentVersion = 1,
            Status = DocumentStatus.AcceptedForIntake,
        }));
        db.SaveChanges();
    }

    private void ChangeClaim(Action<Claim> change)
    {
        using var db = NewContext();
        change(db.Claims.Include(c => c.Facts).Include(c => c.Components).Single());
        db.SaveChanges();
    }

    private void AssertNotSubmitted()
    {
        using var db = NewContext();
        Assert.Equal(ClaimStatus.Draft, db.Claims.Single().Status);
        Assert.Null(db.Claims.Single().Reference);
        Assert.Empty(db.ClaimSubmissions);
    }

    [Fact]
    public async Task Complete_claim_is_received_with_a_reference_for_the_year_in_Oman()
    {
        AddDocuments("police_report", "vehicle_registration");

        var receipt = (await ServiceFor("customer-a").SubmitAsync(claimId, NoException))!.Receipt!;

        Assert.Equal(new ReceiptResponse("AMN-2027-000123", "Received", Now, false), receipt);
        Assert.Equal(receipt, await ServiceFor("customer-a").GetReceiptAsync(claimId));
        using var db = NewContext();
        Assert.Equal("customer-a", db.ClaimSubmissions.Single().SubmittedBy);
    }

    [Fact]
    public async Task Submitting_again_returns_the_same_receipt()
    {
        AddDocuments("police_report", "vehicle_registration");
        var first = await ServiceFor("customer-a").SubmitAsync(claimId, NoException);

        var second = await ServiceFor("customer-a").SubmitAsync(claimId, NoException);

        Assert.Equal(first!.Receipt, second!.Receipt);
        Assert.Equal(123, lastNumber);
    }

    [Fact]
    public async Task Two_clicks_at_the_same_moment_get_the_same_receipt()
    {
        AddDocuments("police_report", "vehicle_registration");
        SubmissionResult? faster = null;

        var slower = await ServiceFor("customer-a", async () =>
            faster = await ServiceFor("customer-a").SubmitAsync(claimId, NoException)).SubmitAsync(claimId, NoException);

        Assert.NotNull(faster!.Receipt);
        Assert.Equal(faster.Receipt, slower!.Receipt);
        using var db = NewContext();
        Assert.Single(db.ClaimSubmissions);
    }

    [Fact]
    public async Task Missing_documents_are_listed_and_nothing_is_submitted()
    {
        AddDocuments("police_report");

        var result = await ServiceFor("customer-a").SubmitAsync(claimId, NoException);

        Assert.Equal("documents_missing", result!.ErrorCode);
        Assert.Equal(["vehicle_registration"], result.Missing);
        AssertNotSubmitted();
    }

    [Fact]
    public async Task Missing_documents_are_allowed_with_an_exception_and_a_reason()
    {
        var result = await ServiceFor("customer-a").SubmitAsync(claimId, new(true, " The registration was in the car "));

        Assert.True(result!.Receipt!.ExceptionRequested);
        using var db = NewContext();
        Assert.Equal("The registration was in the car", db.ClaimSubmissions.Single().ExceptionReason);
    }

    [Fact]
    public async Task Exception_without_a_reason_is_refused()
    {
        var result = await ServiceFor("customer-a").SubmitAsync(claimId, new(true, " "));

        Assert.Equal("exception_reason_required", result!.ErrorCode);
        AssertNotSubmitted();
    }

    [Fact]
    public async Task Facts_and_components_the_customer_has_not_confirmed_are_listed()
    {
        AddDocuments("police_report", "vehicle_registration");
        ChangeClaim(c =>
        {
            c.Facts.Single(f => f.Name == "location").State = FactState.Unknown;
            c.Components.Clear();
        });

        var result = await ServiceFor("customer-a").SubmitAsync(claimId, NoException);

        Assert.Equal("facts_missing", result!.ErrorCode);
        Assert.Equal(["location", "components"], result.Missing);
        AssertNotSubmitted();
    }

    [Fact]
    public async Task Another_customers_claim_is_not_found()
    {
        AddDocuments("police_report", "vehicle_registration");
        Assert.Null(await ServiceFor("customer-b").SubmitAsync(claimId, NoException));

        await ServiceFor("customer-a").SubmitAsync(claimId, NoException);

        Assert.Null(await ServiceFor("customer-b").SubmitAsync(claimId, NoException));
        Assert.Null(await ServiceFor("customer-b").GetReceiptAsync(claimId));
    }

    [Fact]
    public async Task Expired_draft_is_not_found()
    {
        AddDocuments("police_report", "vehicle_registration");
        ChangeClaim(c => c.LastActivityAt = Now.AddDays(-31));

        Assert.Null(await ServiceFor("customer-a").SubmitAsync(claimId, NoException));
        AssertNotSubmitted();
    }

    [Fact]
    public async Task Draft_has_no_receipt_yet()
    {
        Assert.Null(await ServiceFor("customer-a").GetReceiptAsync(claimId));
    }
}
