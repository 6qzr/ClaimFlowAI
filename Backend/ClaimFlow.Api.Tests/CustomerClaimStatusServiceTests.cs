using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaimFlow.Api.Tests;

public class CustomerClaimStatusServiceTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:");

    private readonly ClaimFlowContext db;

    private static readonly DateTimeOffset Now =
        new(2026, 12, 29, 8, 0, 0, TimeSpan.Zero);

    public CustomerClaimStatusServiceTests()
    {
        connection.Open();

        db = new ClaimFlowContext(
            new DbContextOptionsBuilder<ClaimFlowContext>()
                .UseSqlite(connection)
                .UseSnakeCaseNamingConvention()
                .Options
        );

        db.Database.EnsureCreated();
    }

    private CustomerClaimStatusService ServiceFor(
        string customerId)
    {
        return new CustomerClaimStatusService(
            db,
            new FixedCustomer(customerId)
        );
    }

    private record FixedCustomer(
        string Id,
        Guid? PolicyId = null
    ) : ICurrentCustomer
    {
        public Task<bool> CanSeePolicyAsync(Guid policyId)
        {
            return Task.FromResult(policyId == PolicyId);
        }

        public Task<string?> PolicyFlagOnAsync(
            Guid policyId,
            DateOnly incidentDate)
        {
            return Task.FromResult<string?>(null);
        }
    }

    private Claim AddClaim(
        string customerId,
        string? reference,
        ClaimStatus status,
        bool submitted = true)
    {
        var claim = new Claim
        {
            Id = Guid.NewGuid(),
            ReporterId = customerId,
            Reference = reference,
            Status = status,
            CreatedAt = Now,
            LastActivityAt = Now
        };

        db.Claims.Add(claim);

        if (submitted)
        {
            db.ClaimSubmissions.Add(new ClaimSubmission
            {
                ClaimId = claim.Id,
                SubmittedBy = customerId,
                SubmittedAt = Now
            });
        }

        db.SaveChanges();

        return claim;
    }

    [Fact]
    public async Task CustomerSeesOnlyOwnSubmittedClaims()
    {
        AddClaim(
            "customer-a",
            "AMN-2026-000001",
            ClaimStatus.Received
        );

        AddClaim(
            "customer-b",
            "AMN-2026-000002",
            ClaimStatus.SupervisorReview
        );

        AddClaim(
            "customer-a",
            null,
            ClaimStatus.Draft,
            submitted: false
        );

        var result = await ServiceFor("customer-a")
            .ListAsync();

        var claim = Assert.Single(result);

        Assert.Equal("AMN-2026-000001", claim.Reference);
        Assert.Equal("Received", claim.Status);
    }

    [Fact]
    public async Task CustomerCannotReadAnotherCustomersClaim()
    {
        AddClaim(
            "customer-b",
            "AMN-2026-000002",
            ClaimStatus.Received
        );

        var result = await ServiceFor("customer-a")
            .GetAsync("AMN-2026-000002");

        Assert.Null(result);
    }

    [Fact]
    public async Task UnknownClaimReturnsNull()
    {
        var result = await ServiceFor("customer-a")
            .GetAsync("AMN-2026-999999");

        Assert.Null(result);
    }

    [Fact]
    public async Task CustomerWithoutClaimsReturnsEmptyList()
    {
        var result = await ServiceFor("customer-a")
            .ListAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task SubmittedClaimHistoryStartsWithReceived()
    {
        AddClaim(
            "customer-a",
            "AMN-2026-000001",
            ClaimStatus.Received
        );

        var result = await ServiceFor("customer-a")
            .GetAsync("AMN-2026-000001");

        Assert.NotNull(result);

        var history = Assert.Single(result.History);

        Assert.Equal("Received", history.Status);
        Assert.Equal(Now, history.ChangedAt);
    }

    [Fact]
    public async Task ClaimAwaitingInformationRequiresAttention()
    {
        AddClaim(
            "customer-a",
            "AMN-2026-000001",
            ClaimStatus.AwaitingInformation
        );

        var result = await ServiceFor("customer-a")
            .GetAsync("AMN-2026-000001");

        Assert.NotNull(result);
        Assert.True(result.RequiresInformation);
    }

    [Fact]
    public async Task ComponentInformationRequestRequiresAttention()
    {
        var claim = AddClaim(
            "customer-a",
            "AMN-2026-000001",
            ClaimStatus.DepartmentalProcessing
        );

        db.ClaimComponents.Add(new ClaimComponent
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            CategoryCode = "own_vehicle_damage",
            Status = ComponentStatus.AwaitingInformation,
            CreatedAt = Now
        });

        db.SaveChanges();

        var result = await ServiceFor("customer-a")
            .GetAsync("AMN-2026-000001");

        Assert.NotNull(result);
        Assert.True(result.RequiresInformation);

        Assert.Equal(
            "DepartmentalProcessing",
            result.Status
        );
    }
    [Fact]
public async Task HistoryReturnsWorkflowChangesInOrder()
{
    var claim = AddClaim(
        "customer-a",
        "AMN-2026-000001",
        ClaimStatus.DepartmentalProcessing
    );

    var staff = new StaffUser
    {
        Id = Guid.NewGuid(),
        Username = "history-supervisor",
        DisplayName = "Test Supervisor",
        Role = "supervisor",
        IsActive = true
    };

    db.StaffUsers.Add(staff);

    db.ClaimAuditEntries.AddRange(
        new ClaimAuditEntry
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            ActorStaffId = staff.Id,
            ActorRole = "supervisor",
            Action = "Forward",
            PreviousClaimStatus = ClaimStatus.SupervisorReview,
            NewClaimStatus = ClaimStatus.DepartmentalProcessing,
            Reason = "Forwarded",
            CreatedAt = Now.AddHours(2),
            CorrelationId = Guid.NewGuid()
        },

        new ClaimAuditEntry
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            ActorStaffId = staff.Id,
            ActorRole = "supervisor",
            Action = "StartReview",
            PreviousClaimStatus = ClaimStatus.Received,
            NewClaimStatus = ClaimStatus.SupervisorReview,
            Reason = "Review started",
            CreatedAt = Now.AddHours(1),
            CorrelationId = Guid.NewGuid()
        }
    );

    db.SaveChanges();

    var result = await ServiceFor("customer-a")
        .GetAsync("AMN-2026-000001");

    Assert.NotNull(result);

    Assert.Equal(
        new[]
        {
            "Received",
            "SupervisorReview",
            "DepartmentalProcessing"
        },
        result.History.Select(entry => entry.Status)
    );
}

private WebApplicationFactory<Program> CreateApiFactory()
{
    return new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");

            builder.UseSetting("ProvisionStaff", "false");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ClaimFlowContext>();

                services.AddScoped<ClaimFlowContext>(_ =>
                    new ClaimFlowContext(
                        new DbContextOptionsBuilder<ClaimFlowContext>()
                            .UseSqlite(connection)
                            .UseSnakeCaseNamingConvention()
                            .Options
                    ));
            });
        });
}

[Theory]
[InlineData("/api/customer/claims")]
[InlineData("/api/customer/claims/AMN-2026-000001")]
public async Task CustomerApiRequiresAuthentication(string url)
{
    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    var response = await client.GetAsync(url);

    Assert.Equal(
        HttpStatusCode.Unauthorized,
        response.StatusCode
    );
}

[Fact]
public async Task SignedInCustomerCanAccessOnlyOwnClaims()
{
    var customerId = db.Customers.First().Id;

    AddClaim(
        $"customer:{customerId}",
        "AMN-2026-000001",
        ClaimStatus.Received
    );

    AddClaim(
        "customer:another-customer",
        "AMN-2026-000002",
        ClaimStatus.Received
    );

    var now = DateTimeOffset.UtcNow;

    var session = new VerifiedSession
    {
        Id = Guid.NewGuid(),
        Role = "customer-full",
        CustomerId = customerId,
        CreatedAt = now,
        LastActivityAt = now,
        ExpiresAt = now.AddMinutes(30),
        VerificationStatus = "verified"
    };

    db.VerifiedSessions.Add(session);

    db.SaveChanges();

    using var factory = CreateApiFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue(
            "Bearer",
            session.Id.ToString()
        );

    var claims = await client.GetFromJsonAsync<
        List<CustomerClaimSummaryDto>>(
        "/api/customer/claims"
    );

    Assert.NotNull(claims);

    var claim = Assert.Single(claims);

    Assert.Equal("AMN-2026-000001", claim.Reference);

    var ownResponse = await client.GetAsync(
        "/api/customer/claims/AMN-2026-000001"
    );

    Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);

    var otherResponse = await client.GetAsync(
        "/api/customer/claims/AMN-2026-000002"
    );

    Assert.Equal(
        HttpStatusCode.NotFound,
        otherResponse.StatusCode
    );
}

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}