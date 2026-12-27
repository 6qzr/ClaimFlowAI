using ClaimFlow.Api.Models;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class PersonnelClaimDetailsRepositoryTests : IDisposable
{
    private readonly SqliteConnection connection =
        new("DataSource=:memory:;Foreign Keys=True");

    private readonly Guid supervisorId = Guid.NewGuid();
    private readonly Guid otherSupervisorId = Guid.NewGuid();
    private readonly Guid seniorId = Guid.NewGuid();
    private readonly Guid inactiveId = Guid.NewGuid();
    private readonly Guid administratorId = Guid.NewGuid();

    public PersonnelClaimDetailsRepositoryTests()
    {
        connection.Open();

        using var db = NewContext();

        db.Database.EnsureCreated();

        // Create staff members for access tests
        db.StaffUsers.AddRange(
            CreateStaff(supervisorId, PersonnelRoles.Supervisor),
            CreateStaff(otherSupervisorId, PersonnelRoles.Supervisor),
            CreateStaff(seniorId, PersonnelRoles.SeniorSupervisor),
            CreateStaff(inactiveId, PersonnelRoles.Supervisor, false),
            CreateStaff(administratorId, PersonnelRoles.Administrator)
        );

        db.SaveChanges();
    }

    // Create a test database context
    private ClaimFlowContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ClaimFlowContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ClaimFlowContext(options);
    }

    // Create a sample staff member
    private StaffUser CreateStaff(
        Guid id,
        string role,
        bool isActive = true)
    {
        return new StaffUser
        {
            Id = id,
            Username = $"test-{id}",
            DisplayName = "Test Staff",
            Role = role,
            IsActive = isActive
        };
    }

    public void Dispose()
    {
        connection.Dispose();
    }

    // Create a claim with real database records
    private async Task<string> CreateClaim(
        Guid assignedStaffId,
        bool submitted = true,
        AssignmentStatus assignmentStatus = AssignmentStatus.Active)
    {
        using var db = NewContext();

        var claimId = Guid.NewGuid();

        var reference = $"TEST-{Guid.NewGuid()}";

        var now = DateTimeOffset.UtcNow;

        var claim = new Claim
        {
            Id = claimId,
            Reference = reference,
            ReporterId = "test-customer",

            Status = submitted
                ? ClaimStatus.Received
                : ClaimStatus.Draft,

            CreatedAt = now,
            LastActivityAt = now
        };

        db.Claims.Add(claim);

        // Add confirmed incident information
        db.IncidentFacts.AddRange(
            new IncidentFact
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                Name = "incident_date",
                Value = "2026-12-14",
                State = FactState.Confirmed,
                Source = FactSource.Customer
            },

            new IncidentFact
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                Name = "location",
                Value = "Muscat",
                State = FactState.Confirmed,
                Source = FactSource.Customer
            },

            new IncidentFact
            {
                Id = Guid.NewGuid(),
                ClaimId = claimId,
                Name = "description",
                Value = "Car accident",
                State = FactState.Confirmed,
                Source = FactSource.Customer
            }
        );

        // Add a claim component
        db.ClaimComponents.Add(new ClaimComponent
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            CategoryCode = "own_vehicle_damage",
            Status = ComponentStatus.Confirmed,
            CreatedAt = now
        });

        // Add a submission record
        if (submitted)
        {
            db.ClaimSubmissions.Add(new ClaimSubmission
            {
                ClaimId = claimId,
                SubmittedBy = "test-customer",
                SubmittedAt = now
            });
        }

        // Add supervisor assignment
        db.ClaimAssignments.Add(new ClaimAssignment
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            AssignedUserId = assignedStaffId,
            AssignmentType = AssignmentType.Supervisor,
            Status = assignmentStatus,
            AssignedAt = now
        });

        // Add a document and its current version
        var documentId = Guid.NewGuid();

        db.ClaimDocuments.Add(new ClaimDocument
        {
            Id = documentId,
            ClaimId = claimId,
            DocumentTypeCode = "police_report",
            CurrentVersion = 2,
            Status = DocumentStatus.AcceptedForIntake,
            Reason = "Clear document"
        });

        db.DocumentFiles.AddRange(
            new DocumentFile
            {
                Id = Guid.NewGuid(),
                DocumentId = documentId,
                Version = 1,
                StorageKey = Guid.NewGuid().ToString(),
                OriginalName = "old-report.pdf",
                ContentType = "application/pdf",
                SizeBytes = 100,
                Sha256 = new string('0', 64),
                UploadedBy = "test-customer",
                UploadedAt = now
            },

            new DocumentFile
            {
                Id = Guid.NewGuid(),
                DocumentId = documentId,
                Version = 2,
                StorageKey = Guid.NewGuid().ToString(),
                OriginalName = "police-report.pdf",
                ContentType = "application/pdf",
                SizeBytes = 200,
                Sha256 = new string('1', 64),
                UploadedBy = "test-customer",
                UploadedAt = now
            }
        );

        await db.SaveChangesAsync();

        return reference;
    }

    // Test 1: Read real claim details
    [Fact]
    public async Task SupervisorCanReadAssignedClaim()
    {
        var reference = await CreateClaim(supervisorId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, supervisorId);

        Assert.NotNull(result);
        Assert.Equal(reference, result.ClaimReference);
        Assert.Equal("Received", result.Status);
        Assert.Equal("2026-12-14", result.IncidentDate);
        Assert.Equal("Muscat", result.Location);
        Assert.Equal("Car accident", result.Description);

        var component = Assert.Single(result.Components);

        Assert.Equal("Own vehicle damage", component.Name);
        Assert.Equal("Confirmed", component.Status);
    }

    // Test 2: Read only the current document version
    [Fact]
    public async Task ReturnsCurrentDocumentVersion()
    {
        var reference = await CreateClaim(supervisorId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, supervisorId);

        Assert.NotNull(result);

        var document = Assert.Single(result.Documents);

        Assert.Equal("police-report.pdf", document.FileName);
        Assert.Equal("AcceptedForIntake", document.Status);
        Assert.Equal("Clear document", document.Reason);
    }

    // Test 3: Prevent access to another supervisor's claim
    [Fact]
    public async Task SupervisorCannotReadAnotherClaim()
    {
        var reference = await CreateClaim(otherSupervisorId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, supervisorId);

        Assert.Null(result);
    }

    // Test 4: Senior supervisor can read supervisor claims
    [Fact]
    public async Task SeniorSupervisorCanReadClaim()
    {
        var reference = await CreateClaim(supervisorId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, seniorId);

        Assert.NotNull(result);
    }

    // Test 5: Inactive staff cannot read claim details
    [Fact]
    public async Task InactiveStaffCannotReadClaim()
    {
        var reference = await CreateClaim(inactiveId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, inactiveId);

        Assert.Null(result);
    }

    // Test 6: Administrator cannot read personnel claim details
    [Fact]
    public async Task AdministratorCannotReadClaim()
    {
        var reference = await CreateClaim(supervisorId);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, administratorId);

        Assert.Null(result);
    }

    // Test 7: Draft claims cannot be read
    [Fact]
    public async Task DraftClaimCannotBeRead()
    {
        var reference = await CreateClaim(
            supervisorId, submitted: false);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, supervisorId);

        Assert.Null(result);
    }

    // Test 8: Completed assignments do not grant queue access
    [Fact]
    public async Task CompletedAssignmentCannotBeAccessed()
    {
        var reference = await CreateClaim(
            supervisorId,
            assignmentStatus: AssignmentStatus.Completed);

        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            reference, supervisorId);

        Assert.Null(result);
    }

    // Test 9: Unknown claims return null
    [Fact]
    public async Task UnknownClaimReturnsNull()
    {
        using var db = NewContext();

        var repository =
            new PersonnelClaimDetailsRepository(db);

        var result = await repository.GetClaimDetailsAsync(
            "UNKNOWN-CLAIM", supervisorId);

        Assert.Null(result);
    }
}