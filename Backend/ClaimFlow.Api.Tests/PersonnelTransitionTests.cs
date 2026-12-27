using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;

namespace ClaimFlow.Api.Tests;

public class PersonnelTransitionTests
{
    private readonly PersonnelTransitionService service =
        new(new PersonnelService());

    private readonly PersonnelDemoRepository repository = new();

    // Prepare a sample supervisor and claim
    private (
        PersonnelStaffFixture Staff,
        PersonnelClaimDetailsDto Claim,
        List<ClaimAssignment> Assignments) CreateFixture()
    {
        var staff = repository.GetStaff("supervisor")!;
        var assignments = repository.GetAssignments();

        var claim = repository.ToClaimDetailsDto(assignments[0]);

        return (staff, claim, assignments);
    }

    // Create a transition request
    private PersonnelTransitionRequestDto CreateRequest(string action)
    {
        return new PersonnelTransitionRequestDto
        {
            Action = action,
            Reason = "Test reason"
        };
    }

    // Test 1: Start reviewing a received claim
    [Fact]
    public void SupervisorCanStartReview()
    {
        var (staff, claim, assignments) = CreateFixture();

        var result = service.EvaluateTransition(
            staff,
            claim,
            assignments,
            CreateRequest("StartReview"));

        Assert.Equal("SupervisorReview", result.ClaimStatus);
    }

    // Test 2: Forward a component to a department
    [Fact]
    public void SupervisorCanForwardComponent()
    {
        var (staff, claim, assignments) = CreateFixture();

        claim.Status = "SupervisorReview";

        var component = claim.Components[0];

        var result = service.EvaluateTransition(
            staff,
            claim,
            assignments,
            CreateRequest("Forward"),
            component.ComponentId,
            "vehicle_assessment");

        Assert.Equal("DepartmentalProcessing", result.ClaimStatus);
        Assert.Equal("InDepartment", result.ComponentStatus);
        Assert.Equal("vehicle_assessment", result.DepartmentCode);
        Assert.Equal(component.ComponentId, result.ComponentId);
    }

    // Test 3: Return a claim for additional information
    [Fact]
    public void SupervisorCanReturnClaim()
    {
        var (staff, claim, assignments) = CreateFixture();

        claim.Status = "SupervisorReview";

        var result = service.EvaluateTransition(
            staff,
            claim,
            assignments,
            CreateRequest("Return"));

        Assert.Equal("AwaitingInformation", result.ClaimStatus);
    }

    // Test 4: Escalate a claim without changing its status
    [Fact]
    public void SupervisorCanEscalateClaim()
    {
        var (staff, claim, assignments) = CreateFixture();

        claim.Status = "SupervisorReview";

        var result = service.EvaluateTransition(
            staff,
            claim,
            assignments,
            CreateRequest("Escalate"));

        Assert.True(result.IsEscalated);
        Assert.Equal("SupervisorReview", result.ClaimStatus);
    }

    // Test 5: Reject forwarding before starting review
    [Fact]
    public void CannotForwardReceivedClaim()
    {
        var (staff, claim, assignments) = CreateFixture();

        Assert.Throws<InvalidOperationException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("Forward"),
                claim.Components[0].ComponentId,
                "vehicle_assessment"));
    }

    // Test 6: Reject an empty reason
    [Fact]
    public void TransitionRequiresReason()
    {
        var (staff, claim, assignments) = CreateFixture();

        var request = new PersonnelTransitionRequestDto
        {
            Action = "StartReview",
            Reason = ""
        };

        Assert.Throws<ArgumentException>(() =>
            service.EvaluateTransition(
                staff, claim, assignments, request));
    }

    // Test 7: Reject inactive staff
    [Fact]
    public void InactiveStaffCannotPerformTransition()
    {
        var (staff, claim, assignments) = CreateFixture();

        staff.IsActive = false;

        Assert.Throws<UnauthorizedAccessException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("StartReview")));
    }

    // Test 8: Prevent access to another supervisor's claim
    [Fact]
    public void SupervisorCannotAccessAnotherClaim()
    {
        var (staff, claim, assignments) = CreateFixture();

        claim = repository.ToClaimDetailsDto(assignments[1]);

        Assert.Throws<UnauthorizedAccessException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("StartReview")));
    }

    // Test 9: Reject an unsupported action
    [Fact]
    public void InvalidActionIsRejected()
    {
        var (staff, claim, assignments) = CreateFixture();

        Assert.Throws<ArgumentException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("InvalidAction")));
    }

    // Test 10: Prevent forwarding an unknown component
    [Fact]
    public void CannotForwardUnknownComponent()
    {
        var (staff, claim, assignments) = CreateFixture();

        claim.Status = "SupervisorReview";

        Assert.Throws<KeyNotFoundException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("Forward"),
                Guid.NewGuid(),
                "vehicle_assessment"));
    }

    // Test 11: Reject department officers performing supervisor actions
    [Fact]
    public void DepartmentOfficerCannotPerformSupervisorAction()
    {
        var staff = repository.GetStaff("department")!;
        var assignments = repository.GetAssignments();
        var claim = repository.ToClaimDetailsDto(assignments[2]);

        Assert.Throws<UnauthorizedAccessException>(() =>
            service.EvaluateTransition(
                staff,
                claim,
                assignments,
                CreateRequest("StartReview")));
    }

    // Test 12: Senior supervisors can handle escalated claims
    [Fact]
    public void SeniorSupervisorCanReviewEscalatedClaim()
    {
        var (_, claim, assignments) = CreateFixture();

        var staff = repository.GetStaff("senior")!;

        var result = service.EvaluateTransition(
            staff,
            claim,
            assignments,
            CreateRequest("StartReview"),
            isEscalated: true);

        Assert.Equal("SupervisorReview", result.ClaimStatus);
        Assert.True(result.IsEscalated);
    }
}