using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ClaimFlow.SharedKernel.Auth;

public static class AuthenticationExtensions
{
    /// <summary>
    /// Registers the token service, checks a bearer token on every request and adds the role policies of
    /// <see cref="Policies"/> (foundation task 2.7, D5).
    /// Outside Development the API refuses to start without a valid <c>Jwt:SigningKey</c>. In Development
    /// (tests, <c>dotnet run</c>) a missing key is replaced by a random one, so tokens last until restart.
    /// </summary>
    public static IServiceCollection AddPlatformAuthentication(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        string? developmentKey = null;
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Section))
            .PostConfigure(jwt =>
            {
                if (string.IsNullOrWhiteSpace(jwt.SigningKey) && environment.IsDevelopment())
                    jwt.SigningKey = developmentKey ??= JwtOptions.NewKey();
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false; // keep "role", "scope" and "department" as they are
                bearer.TokenValidationParameters = TokenService.ValidationParameters(jwt.Value);
            });
        // Default deny: an endpoint without a policy still needs a valid token (task 2.7b).
        services.AddAuthorizationBuilder().AddPlatformPolicies();
        return services;
    }
}
