using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Claim = ClaimFlow.SharedKernel.Business.Claim;

namespace ClaimFlow.SharedKernel.Auth;

/// <summary>
/// The customer data scope of the access-roles spec (foundation task 2.7b). A customer-full token reaches
/// its customer's claims; a customer-policy-only token reaches only its one policy's claims. A claim outside
/// the scope answers exactly like a claim that does not exist, so a guessed ID reveals nothing.
/// Staff scopes (queues, departments) are checked by the personnel module.
/// </summary>
public static class ClaimScope
{
    /// <summary>The caller's claims only. Any token that is not a customer token with a valid scope sees none.</summary>
    public static IQueryable<Claim> VisibleTo(this IQueryable<Claim> claims, ClaimsPrincipal user)
    {
        if (!Guid.TryParse(user.FindFirstValue(TokenClaims.Scope), out var scope))
            return claims.Where(_ => false);

        return user.FindFirstValue(TokenClaims.Role) switch
        {
            Roles.CustomerFull => claims.Where(c => c.CustomerId == scope),
            Roles.CustomerPolicyOnly => claims.Where(c => c.PolicyId == scope),
            _ => claims.Where(_ => false),
        };
    }

    /// <summary>The one answer for "missing" and "not yours": 404 with the problem code <c>not_found</c>.</summary>
    public static IResult NotFound() => Results.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Not found",
        extensions: new Dictionary<string, object?> { ["code"] = "not_found" });
}
