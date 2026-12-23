using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

namespace ClaimFlow.Api.Tests;

public class PersonnelTransitionControllerTests
{
    private const string ClaimReference = "AMN-2026-000123";

    private readonly Guid componentId =
        Guid.Parse("77777777-7777-4777-8777-777777777777");

    private readonly PersonnelService service = new();

    private readonly PersonnelDemoRepository repository = new();

    // Create the controller for testing
    private PersonnelDemoController CreateController(
        string environment = "Development")
    {
        return new PersonnelDemoController(
            service,
            repository,
            new TestEnvironment
            {
                EnvironmentName = environment
            });
    }

    // Execute a supervisor action
    private IActionResult Execute(
        PersonnelDemoController controller,
        string action,
        string scenario = "supervisor",
        Guid? component = null)
    {
        return controller.ApplyTransition(
            ClaimReference,
            new PersonnelTransitionRequestDto
            {
                Action = action,
                Reason = "Test reason"
            },
            new PersonnelTransitionService(service),
            scenario,
            component);
    }

    // Test 1: Start review and read the updated status
    [Fact]
    public void StartReviewUpdatesClaimStatus()
    {
        var controller = CreateController();

        var result = Execute(controller, "StartReview");

        Assert.IsType<OkObjectResult>(result);

        var response = Assert.IsType<OkObjectResult>(
            controller.GetClaimDetails(
                ClaimReference, "supervisor"));

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Equal("SupervisorReview", details.Status);
    }

    // Test 2: Forwarded components appear in the department queue
    [Fact]
    public void ForwardAddsComponentToDepartmentQueue()
    {
        var controller = CreateController();

        Execute(controller, "StartReview");

        var result = Execute(
            controller,
            "Forward",
            component: componentId);

        Assert.IsType<OkObjectResult>(result);

        var response = Assert.IsType<OkObjectResult>(
            controller.GetQueue("department"));

        var queue =
            Assert.IsType<List<PersonnelQueueDto>>(response.Value);

        Assert.Contains(queue, item =>
            item.ClaimReference == ClaimReference &&
            item.ComponentId == componentId &&
            item.Status == "InDepartment");
    }

    // Test 3: Prevent forwarding the same component twice
    [Fact]
    public void DuplicateForwardIsRejected()
    {
        var controller = CreateController();

        Execute(controller, "StartReview");

        Execute(
            controller,
            "Forward",
            component: componentId);

        var result = Execute(
            controller,
            "Forward",
            component: componentId);

        var response = Assert.IsType<ObjectResult>(result);

        Assert.Equal(409, response.StatusCode);

        var queueResponse = Assert.IsType<OkObjectResult>(
            controller.GetQueue("department"));

        var queue =
            Assert.IsType<List<PersonnelQueueDto>>(queueResponse.Value);

        Assert.Single(queue.Where(item =>
            item.ComponentId == componentId));
    }

    // Test 4: Return a claim for additional information
    [Fact]
    public void ReturnUpdatesClaimStatus()
    {
        var controller = CreateController();

        Execute(controller, "StartReview");

        var result = Execute(controller, "Return");

        Assert.IsType<OkObjectResult>(result);

        var response = Assert.IsType<OkObjectResult>(
            controller.GetClaimDetails(
                ClaimReference, "supervisor"));

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Equal("AwaitingInformation", details.Status);
    }

    // Test 5: Escalated claims move to the senior supervisor
    [Fact]
    public void EscalatedClaimMovesToSeniorSupervisor()
    {
        var controller = CreateController();

        var result = Execute(controller, "Escalate");

        Assert.IsType<OkObjectResult>(result);

        Assert.IsType<NotFoundResult>(
            controller.GetClaimDetails(
                ClaimReference, "supervisor"));

        var response = Assert.IsType<OkObjectResult>(
            controller.GetClaimDetails(
                ClaimReference, "senior"));

        var details =
            Assert.IsType<PersonnelClaimDetailsDto>(response.Value);

        Assert.Equal("Received", details.Status);
    }

    // Test 6: Prevent department officers from performing supervisor actions
    [Fact]
    public void DepartmentOfficerCannotPerformTransition()
    {
        var controller = CreateController();

        var result = Execute(
            controller, "StartReview", "department");

        var response = Assert.IsType<ObjectResult>(result);

        Assert.Equal(403, response.StatusCode);
    }

    // Test 7: Reject invalid workflow actions
    [Fact]
    public void InvalidActionReturnsBadRequest()
    {
        var controller = CreateController();

        var result = Execute(controller, "InvalidAction");

        var response = Assert.IsType<ObjectResult>(result);

        Assert.Equal(400, response.StatusCode);
    }

    // Test 8: Demo transitions are unavailable in production
    [Fact]
    public void TransitionIsDisabledInProduction()
    {
        var controller = CreateController("Production");

        var result = Execute(controller, "StartReview");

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