using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ClaimFlow.SharedKernel.Auth;

/// <summary>What a module asks the token service for. The caller decides the lifetime from its own rules.</summary>
public sealed record TokenRequest(
    string Subject, string Role, TimeSpan Lifetime, string? Scope = null, string? Department = null);

public sealed record IssuedToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>
/// The one shared token service (design D5). T1 issues customer tokens after OTP, T4 issues personnel
/// tokens at staff sign-in; both call <see cref="Issue"/>. The API checks every token it receives with
/// the same key, issuer and audience (<see cref="ValidationParameters"/>).
/// </summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock)
{
    private readonly JwtOptions _jwt = options.Value;

    public IssuedToken Issue(TokenRequest request)
    {
        Check(request);
        var now = clock.GetUtcNow();
        var expires = now + request.Lifetime;

        var claims = new Dictionary<string, object>
        {
            [TokenClaims.Subject] = request.Subject,
            [TokenClaims.Role] = request.Role,
        };
        if (request.Scope is not null) claims[TokenClaims.Scope] = request.Scope;
        if (request.Department is not null) claims[TokenClaims.Department] = request.Department;

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Claims = claims,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(_jwt), SecurityAlgorithms.HmacSha256),
        });
        return new IssuedToken(token, expires);
    }

    /// <summary>How the API checks an incoming token: our key, issuer and audience, not expired, HS256 only.</summary>
    public static TokenValidationParameters ValidationParameters(JwtOptions jwt) => new()
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = SigningKey(jwt),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RoleClaimType = TokenClaims.Role,
        NameClaimType = TokenClaims.Subject,
        ClockSkew = TimeSpan.FromSeconds(30),
    };

    private static SymmetricSecurityKey SigningKey(JwtOptions jwt) => new(Convert.FromBase64String(jwt.SigningKey!));

    /// <summary>The token rules of the access-roles spec: one known role, a scope for customers, a department for officers.</summary>
    private static void Check(TokenRequest request)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Subject);
        if (!Roles.All.Contains(request.Role))
            throw new ArgumentException($"Unknown role '{request.Role}'.", nameof(request));
        if (request.Lifetime <= TimeSpan.Zero)
            throw new ArgumentException("The lifetime must be positive.", nameof(request));
        if (Roles.IsCustomer(request.Role) == string.IsNullOrWhiteSpace(request.Scope))
            throw new ArgumentException("Customer tokens need a scope (customer or policy ID); other roles have none.", nameof(request));
        if ((request.Role == Roles.DepartmentOfficer) == string.IsNullOrWhiteSpace(request.Department))
            throw new ArgumentException("Only department officers carry a department, and they always do.", nameof(request));
    }
}
