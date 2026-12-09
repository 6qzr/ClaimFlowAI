using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Claim = ClaimFlow.SharedKernel.Business.Claim;

namespace ClaimFlow.Api.Tests;

/// <summary>Foundation task 2.7b: default deny, role policies and the customer claim scope.</summary>
public sealed class AuthorizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Drafts = "/api/incidents/drafts";

    [Fact]
    public async Task A_request_without_a_token_is_refused()
    {
        var response = await factory.CreateClient().GetAsync(Drafts);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_endpoint_without_a_policy_still_needs_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/admin/departments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_checks_need_no_token()
    {
        var response = await factory.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_is_refused()
    {
        var jwt = factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var forger = new TokenService(Options.Create(new JwtOptions
        {
            SigningKey = JwtOptions.NewKey(), Issuer = jwt.Issuer, Audience = jwt.Audience,
        }), TimeProvider.System);
        var token = forger.Issue(new TokenRequest("intruder", Roles.CustomerFull, TimeSpan.FromMinutes(5), Guid.NewGuid().ToString()));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var response = await client.GetAsync(Drafts);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Supervisor)]
    [InlineData(Roles.DepartmentOfficer)]
    [InlineData(Roles.Administrator)]
    [InlineData(Roles.AiService)]
    public async Task Staff_and_services_cannot_use_customer_endpoints(string role)
    {
        var response = await factory.CreateClientAs(role).GetAsync(Drafts);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.CustomerFull)]
    [InlineData(Roles.CustomerPolicyOnly)]
    public async Task Both_kinds_of_customer_use_customer_endpoints(string role)
    {
        var response = await factory.CreateClientAs(role).GetAsync(Drafts);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static readonly Guid Customer = Guid.NewGuid(), OtherCustomer = Guid.NewGuid();
    private static readonly Guid Policy = Guid.NewGuid(), SecondPolicy = Guid.NewGuid(), OtherPolicy = Guid.NewGuid();

    private static readonly IQueryable<Claim> Claims = new[]
    {
        new Claim { Id = Guid.NewGuid(), CustomerId = Customer, PolicyId = Policy },
        new Claim { Id = Guid.NewGuid(), CustomerId = Customer, PolicyId = SecondPolicy },
        new Claim { Id = Guid.NewGuid(), CustomerId = OtherCustomer, PolicyId = OtherPolicy },
        new Claim { Id = Guid.NewGuid(), CustomerId = null, PolicyId = Policy }, // Option B: policy only
    }.AsQueryable();

    [Fact]
    public void A_full_customer_sees_every_claim_of_its_customer_and_no_other()
    {
        var visible = Claims.VisibleTo(User(Roles.CustomerFull, Customer.ToString())).ToList();

        Assert.Equal(2, visible.Count);
        Assert.All(visible, c => Assert.Equal(Customer, c.CustomerId));
    }

    [Fact]
    public void A_policy_only_customer_sees_only_that_policy()
    {
        var visible = Claims.VisibleTo(User(Roles.CustomerPolicyOnly, Policy.ToString())).ToList();

        Assert.Equal(2, visible.Count);
        Assert.All(visible, c => Assert.Equal(Policy, c.PolicyId));
    }

    [Theory]
    [InlineData(Roles.Supervisor, null)]
    [InlineData(Roles.CustomerFull, null)]
    [InlineData(Roles.CustomerFull, "not-a-guid")]
    public void Any_other_caller_sees_no_claim(string role, string? scope)
    {
        Assert.Empty(Claims.VisibleTo(User(role, scope)));
    }

    private static ClaimsPrincipal User(string role, string? scope)
    {
        var claims = new List<System.Security.Claims.Claim> { new(TokenClaims.Role, role) };
        if (scope is not null) claims.Add(new(TokenClaims.Scope, scope));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}
