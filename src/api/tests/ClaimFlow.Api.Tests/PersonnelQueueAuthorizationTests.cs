using System.Net;
using System.Net.Http.Headers;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ClaimFlow.Api.Tests;

public sealed class PersonnelQueueAuthorizationTests(
    WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string QueueEndpoint =
        "/api/personnel/queue";

    [Fact]
    public async Task Queue_without_token_returns_unauthorized()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(QueueEndpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Queue_with_invalid_token_returns_unauthorized()
    {
        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", "invalid-token");

        var response = await client.GetAsync(QueueEndpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Supervisor)]
    [InlineData(Roles.SeniorSupervisor)]
    public async Task Supervisor_roles_can_reach_queue(
        string role)
    {
        using var client = factory.CreateClientAs(role);

        var response = await client.GetAsync(QueueEndpoint);

        Assert.Equal(
            HttpStatusCode.NotImplemented,
            response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.CustomerFull)]
    [InlineData(Roles.CustomerPolicyOnly)]
    [InlineData(Roles.DepartmentOfficer)]
    [InlineData(Roles.Administrator)]
    [InlineData(Roles.ManagementViewer)]
    [InlineData(Roles.AiService)]
    public async Task Other_roles_cannot_access_supervisor_queue(
        string role)
    {
        using var client = factory.CreateClientAs(role);

        var response = await client.GetAsync(QueueEndpoint);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
