using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClaimFlow.Api.Filters;

// Put on a controller whose actions need a signed-in customer. It runs as an authorization
// filter, the first filter stage, before the request body is read or validated. It reads T1's
// session from "Authorization: Bearer <token>": no valid session means 401 and the action never
// runs; otherwise the session goes to SessionCustomer, so the services know who is calling.
[AttributeUsage(AttributeTargets.Class)]
public class SignedInAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var session = await services.GetRequiredService<CurrentSession>().GetAsync();
        if (session == null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        services.GetRequiredService<SessionCustomer>().Use(session);
    }
}
