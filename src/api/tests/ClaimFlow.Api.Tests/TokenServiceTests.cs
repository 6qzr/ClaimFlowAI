using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Tests;

/// <summary>Foundation task 2.7 (part a): the shared token service and the bearer-token check (D5).</summary>
public sealed class TokenServiceTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData(null, "not set")]
    [InlineData("replace-me", "placeholder")]
    [InlineData("not base64!", "Base64")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAA==", "16 bytes")]
    public void Unusable_keys_are_refused(string? key, string reason) =>
        Assert.Contains(reason, JwtOptions.KeyProblem(key));

    [Fact]
    public void A_random_32_byte_key_is_accepted() =>
        Assert.Null(JwtOptions.KeyProblem(JwtOptions.NewKey()));

    [Theory]
    [InlineData(null)]
    [InlineData("replace-me")]
    public void Outside_development_the_api_does_not_start_with_a_bad_key(string? key)
    {
        using var production = factory.WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Production");
            host.UseSetting("Documents:StoragePath", Path.GetTempPath()); // only the key is wrong here
            if (key is not null) host.UseSetting("Jwt:SigningKey", key);
        });

        var error = Assert.Throws<OptionsValidationException>(() => production.CreateClient());
        Assert.Contains("Jwt:SigningKey", error.Message);
    }

    [Fact]
    public async Task An_issued_token_is_accepted_with_its_claims()
    {
        var token = Tokens().Issue(new TokenRequest("officer-7", Roles.DepartmentOfficer, TimeSpan.FromMinutes(5),
            Department: "vehicle_assessment"));

        var result = await AuthenticateAsync(token.Token);

        Assert.True(result.Succeeded);
        Assert.Equal("officer-7", result.Principal!.Identity!.Name);
        Assert.True(result.Principal.IsInRole(Roles.DepartmentOfficer));
        Assert.Equal("vehicle_assessment", result.Principal.FindFirst(TokenClaims.Department)?.Value);
    }

    [Fact]
    public async Task A_changed_token_is_refused()
    {
        var token = Tokens().Issue(new TokenRequest("customer-1", Roles.CustomerFull, TimeSpan.FromMinutes(5),
            Scope: "customer-1")).Token;
        var tampered = token[..^2] + (token[^2] == 'A' ? "B" : "A") + token[^1];

        Assert.False((await AuthenticateAsync(tampered)).Succeeded);
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        var jwt = factory.Services.GetRequiredService<IOptions<JwtOptions>>();
        var anHourAgo = new FixedClock(DateTimeOffset.UtcNow.AddHours(-1));
        var token = new TokenService(jwt, anHourAgo)
            .Issue(new TokenRequest("supervisor-1", Roles.Supervisor, TimeSpan.FromMinutes(5)));

        Assert.False((await AuthenticateAsync(token.Token)).Succeeded);
    }

    [Theory]
    [InlineData("auditor", null, null)]                         // not a role
    [InlineData(Roles.CustomerFull, null, null)]                // customer without a scope
    [InlineData(Roles.DepartmentOfficer, null, null)]           // officer without a department
    [InlineData(Roles.Supervisor, null, "vehicle_assessment")]  // department on a non-officer
    [InlineData(Roles.Administrator, "customer-1", null)]       // scope on a non-customer
    public void Requests_that_break_the_role_rules_are_refused(string role, string? scope, string? department) =>
        Assert.Throws<ArgumentException>(() =>
            Tokens().Issue(new TokenRequest("someone", role, TimeSpan.FromMinutes(5), scope, department)));

    private TokenService Tokens() => factory.Services.GetRequiredService<TokenService>();

    /// <summary>Runs the API's own bearer-token check on a request carrying <paramref name="token"/>.</summary>
    private async Task<AuthenticateResult> AuthenticateAsync(string token)
    {
        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = $"Bearer {token}";
        return await context.AuthenticateAsync();
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
