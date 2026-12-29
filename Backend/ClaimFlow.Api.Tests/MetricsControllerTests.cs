using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class MetricsControllerTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly ClaimFlowContext db;

    public MetricsControllerTests()
    {
        connection.Open();
        db = new(new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection).UseSnakeCaseNamingConvention().Options);
        db.Database.EnsureCreated();

        // Two submitted claims and one draft
        AddClaim("2026-12-01T10:00:00+04:00", "windscreen", "fire");
        AddClaim("2026-12-10T10:00:00+04:00", "theft");
        db.Claims.Add(new Claim { Id = Guid.NewGuid(), ReporterId = "customer:1" });
        db.SaveChanges();
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    private void AddClaim(string submittedAt, params string[] categories)
    {
        var claim = new Claim { Id = Guid.NewGuid(), ReporterId = "customer:1", Status = ClaimStatus.Received };
        claim.Components.AddRange(categories.Select(c => new ClaimComponent { Id = Guid.NewGuid(), CategoryCode = c }));
        db.Claims.Add(claim);
        db.ClaimSubmissions.Add(new ClaimSubmission { ClaimId = claim.Id, SubmittedAt = DateTimeOffset.Parse(submittedAt) });
    }

    private async Task<Metrics> Get(DateOnly? from = null, DateOnly? to = null, string? department = null, string? category = null) =>
        (Metrics)((OkObjectResult)await new MetricsController(new MetricsService(db)).Get(from, to, department, category)).Value!;

    [Fact]
    public async Task Counts_submitted_claims_but_not_drafts()
    {
        var metrics = await Get();

        Assert.Equal(2, metrics.OpenClaims);
        Assert.Equal(1, metrics.ByCategory["windscreen"]);
        // Windscreen and fire go to the same department, so that claim counts once there
        Assert.Equal(1, metrics.ByDepartment["vehicle_assessment"]);
    }

    [Fact]
    public async Task Leaves_out_closed_claims()
    {
        var claim = db.Claims.First(c => c.Status == ClaimStatus.Received);
        claim.Status = ClaimStatus.Closed;
        db.SaveChanges();

        Assert.Equal(1, (await Get()).OpenClaims);
    }

    [Fact]
    public async Task Filters_by_date_and_department()
    {
        Assert.Equal(1, (await Get(from: new DateOnly(2026, 12, 5))).OpenClaims);
        Assert.Equal(1, (await Get(to: new DateOnly(2026, 12, 1))).OpenClaims);
        Assert.Equal(1, (await Get(department: "special_investigation")).OpenClaims);
        Assert.Equal(0, (await Get(department: "roadside_service")).OpenClaims);
    }

    [Fact]
    public async Task Filters_by_category_and_counts_per_day()
    {
        var metrics = await Get(category: "theft");

        Assert.Equal(1, metrics.OpenClaims);
        Assert.Equal(1, metrics.ByDay["2026-12-10"]);
    }

    [Fact]
    public async Task Counts_open_work_per_supervisor()
    {
        var supervisor = Guid.NewGuid();
        db.StaffUsers.Add(new StaffUser { Id = supervisor, Username = "sara", DisplayName = "Sara", Role = "supervisor" });
        var claimId = db.ClaimSubmissions.AsEnumerable().First().ClaimId;
        foreach (var status in new[] { AssignmentStatus.Active, AssignmentStatus.Completed })
        {
            db.ClaimAssignments.Add(new ClaimAssignment
            {
                Id = Guid.NewGuid(), ClaimId = claimId, AssignedUserId = supervisor,
                AssignmentType = AssignmentType.Supervisor, Status = status,
            });
        }
        db.SaveChanges();

        var metrics = await Get();

        var work = Assert.Single(metrics.BySupervisor);
        Assert.Equal(("Sara", 1), (work.Name, work.OpenClaims));
    }

    [Fact]
    public async Task Keeps_supervisors_with_the_same_name_apart()
    {
        foreach (var claimId in db.ClaimSubmissions.Select(s => s.ClaimId).Take(2).ToList())
        {
            var id = Guid.NewGuid();
            db.StaffUsers.Add(new StaffUser { Id = id, Username = id.ToString(), DisplayName = "Sara", Role = "supervisor" });
            db.ClaimAssignments.Add(new ClaimAssignment
            {
                Id = Guid.NewGuid(), ClaimId = claimId, AssignedUserId = id,
                AssignmentType = AssignmentType.Supervisor, Status = AssignmentStatus.Active,
            });
        }
        db.SaveChanges();

        var metrics = await Get();

        Assert.Equal(2, metrics.BySupervisor.Count);
    }

    [Fact]
    public async Task Rejects_a_backwards_date_range()
    {
        var result = await new MetricsController(new MetricsService(db)).Get(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 1), null, null);

        Assert.Equal(400, ((ObjectResult)result).StatusCode);
    }
}
