using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

namespace ClaimFlow.Api.Tests;

public class PersonnelClaimDetailsTests
{
    // Create a test controller
    private PersonnelDemoController CreateController(
        string environment = "Development")
    {
        var service = new PersonnelService();
        var repository = new PersonnelDemoRepository();

        return new PersonnelDemoController(
            service,
            repository,
            new TestEnvironment
            {
                EnvironmentName = environment
            });
    }

    // Test 1: Supervisor can view their own claim
    [Fact]
    public void SupervisorCanViewOwnClaim()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000123", "supervisor");

        var response = Assert.IsType<OkObjectResult>(result);

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Equal("AMN-2026-000123", details.ClaimReference);
        Assert.Equal("Received", details.Status);
        Assert.Equal("Muscat", details.Location);
        Assert.Single(details.Components);
        Assert.Equal(2, details.Documents.Count);
    }

    // Test 2: Supervisor cannot view another supervisor's claim
    [Fact]
    public void SupervisorCannotViewAnotherClaim()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000124", "supervisor");

        Assert.IsType<NotFoundResult>(result);
    }

    // Test 3: Senior supervisor can view supervisor claims
    [Fact]
    public void SeniorSupervisorCanViewClaim()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000124", "senior");

        Assert.IsType<OkObjectResult>(result);
    }

    // Test 4: Department officer can view department claims
    [Fact]
    public void DepartmentOfficerCanViewClaim()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000125", "department");

        var response = Assert.IsType<OkObjectResult>(result);

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Equal("DepartmentalProcessing", details.Status);

        var component = Assert.Single(details.Components);

        Assert.Equal("Own vehicle damage", component.Name);
        Assert.Equal("InDepartment", component.Status);
    }

    // Test 5: Department officer cannot view supervisor claims
    [Fact]
    public void DepartmentOfficerCannotViewSupervisorClaim()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000123", "department");

        Assert.IsType<NotFoundResult>(result);
    }

    // Test 6: Unknown claim returns 404
    [Fact]
    public void UnknownClaimReturns404()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "UNKNOWN", "supervisor");

        Assert.IsType<NotFoundResult>(result);
    }

    // Test 7: Check document details and status
    [Fact]
    public void ClaimContainsDocumentDetails()
    {
        var controller = CreateController();

        var result = controller.GetClaimDetails(
            "AMN-2026-000123", "supervisor");

        var response = Assert.IsType<OkObjectResult>(result);

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Contains(details.Documents, d =>
            d.Name == "Police report" &&
            d.Status == "AcceptedForIntake");

        Assert.Contains(details.Documents, d =>
            d.Name == "Vehicle photo" &&
            d.Status == "ManualVerificationPending");
    }

    // Test 8: Demo API is not available in production
    [Fact]
    public void DemoIsDisabledInProduction()
    {
        var controller = CreateController("Production");

        var result = controller.GetClaimDetails(
            "AMN-2026-000123", "supervisor");

        Assert.IsType<NotFoundResult>(result);
    }

    // Sample environment used only for testing
    private class TestEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "";

        public string ContentRootPath { get; set; } = "";

        public string WebRootPath { get; set; } = "";

        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();

        public IFileProvider WebRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}