using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// Finds the signed-in session from the request header "Authorization: Bearer <token>".
// Controllers ask this class "who is calling?" instead of trusting ids in the request.
public class CurrentSession(IIdentityRepository identity, IHttpContextAccessor http, TimeProvider clock)
{
    // Returns the session, or null when there is no token, a wrong token or an expired session.
    // Every successful call counts as activity and resets the 30 minutes (BR-ID-04).
    public async Task<VerifiedSession?> GetAsync()
    {
        var header = http.HttpContext?.Request.Headers.Authorization.ToString() ?? "";
        if (!header.StartsWith("Bearer ") || !Guid.TryParse(header["Bearer ".Length..], out var token))
        {
            return null;
        }

        var session = await identity.FindSessionAsync(token);
        var now = clock.GetUtcNow();
        if (session == null || now > session.ExpiresAt)
        {
            return null;
        }

        session.LastActivityAt = now;
        session.ExpiresAt = now + VerificationService.SessionTimeout;
        await identity.SaveChangesAsync();
        return session;
    }
}