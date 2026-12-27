using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Authentication;

public class StaffAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "StaffSession";

    private readonly StaffAuthenticationService _authenticationService;

    public StaffAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        StaffAuthenticationService authenticationService)
        : base(options, logger, encoder)
    {
        _authenticationService = authenticationService;
    }

    protected override async Task<AuthenticateResult>
        HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();

        if (!AuthenticationHeaderValue.TryParse(
                header, out var authorization) ||
            !string.Equals(
                authorization.Scheme,
                "Bearer",
                StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        var staff = await _authenticationService.GetStaffAsync(
            authorization.Parameter);

        if (staff == null)
        {
            return AuthenticateResult.Fail(
                "Invalid or expired staff session.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, staff.Id.ToString()),
            new(ClaimTypes.Name, staff.DisplayName),
            new(ClaimTypes.Role, staff.Role)
        };

        if (staff.DepartmentCode != null)
        {
            claims.Add(new Claim(
                "department_code",
                staff.DepartmentCode));
        }

        var identity = new ClaimsIdentity(
            claims,
            SchemeName);

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal,
            SchemeName);

        return AuthenticateResult.Success(ticket);
    }
}