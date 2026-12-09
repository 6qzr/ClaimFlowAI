using ClaimFlow.Modules.Personnel.Services;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

public sealed class PersonnelAuthTests(
    WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly TimeSpan SessionLength =
        TimeSpan.FromMinutes(30);

    private static readonly Guid StaffUserId =
        Guid.Parse("11111111-1111-4111-8111-111111111111");

    [Theory]
    [InlineData(Roles.Supervisor, null)]
    [InlineData(Roles.SeniorSupervisor, null)]
    [InlineData(Roles.DepartmentOfficer, "vehicle_assessment")]
    public async Task Verified_staff_receives_valid_token(
        string role,
        string? department)
    {
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<PersonnelTokenService>();

        var response = service.IssueForVerifiedStaff(
            StaffUserId,
            role,
            SessionLength,
            department);

        Assert.False(
            string.IsNullOrWhiteSpace(response.AccessToken));

        Assert.True(
            response.ExpiresAt > DateTimeOffset.UtcNow);

        var context = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider
        };

        context.Request.Headers.Authorization =
            $"Bearer {response.AccessToken}";

        var result = await context.AuthenticateAsync();

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Principal);

        Assert.Equal(
            StaffUserId.ToString(),
            result.Principal.Identity!.Name);

        Assert.True(result.Principal.IsInRole(role));

        Assert.Equal(
            department,
            result.Principal
                .FindFirst(TokenClaims.Department)?.Value);
    }

    [Theory]
    [InlineData(Roles.CustomerFull)]
    [InlineData(Roles.CustomerPolicyOnly)]
    [InlineData(Roles.Administrator)]
    [InlineData(Roles.ManagementViewer)]
    [InlineData(Roles.AiService)]
    [InlineData("unknown-role")]
    public void Non_personnel_roles_are_rejected(string role)
    {
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<PersonnelTokenService>();

        Assert.Throws<ArgumentException>(() =>
            service.IssueForVerifiedStaff(
                StaffUserId,
                role,
                SessionLength));
    }

    [Theory]
    [InlineData(Roles.DepartmentOfficer, null)]
    [InlineData(Roles.Supervisor, "vehicle_assessment")]
    public void Invalid_department_rules_are_rejected(
        string role,
        string? department)
    {
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<PersonnelTokenService>();

        Assert.Throws<ArgumentException>(() =>
            service.IssueForVerifiedStaff(
                StaffUserId,
                role,
                SessionLength,
                department));
    }

    [Fact]
    public void Empty_staff_id_is_rejected()
    {
        using var scope = factory.Services.CreateScope();

        var service = scope.ServiceProvider
            .GetRequiredService<PersonnelTokenService>();

        Assert.Throws<ArgumentException>(() =>
            service.IssueForVerifiedStaff(
                Guid.Empty,
                Roles.Supervisor,
                SessionLength));
    }
}
