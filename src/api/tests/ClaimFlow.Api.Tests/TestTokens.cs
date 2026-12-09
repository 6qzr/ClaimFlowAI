using System.Net.Http.Headers;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>Clients that call the API as one role, with a token from the shared token service (task 2.7b).</summary>
internal static class TestTokens
{
    /// <summary>The synthetic customer or policy ID in test customer tokens.</summary>
    public static readonly Guid CustomerScope = Guid.Parse("c0ffee00-0000-4000-8000-000000000001");

    public static HttpClient CreateClientAs(this WebApplicationFactory<Program> factory, string role)
    {
        var token = factory.Services.GetRequiredService<TokenService>().Issue(new TokenRequest(
            Subject: "test-user",
            Role: role,
            Lifetime: TimeSpan.FromMinutes(5),
            Scope: Roles.IsCustomer(role) ? CustomerScope.ToString() : null,
            Department: role == Roles.DepartmentOfficer ? "vehicle_assessment" : null));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return client;
    }
}
