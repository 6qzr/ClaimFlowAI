using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ClaimFlow.Modules.Personnel.Endpoints;

public static class QueueEndpoints
{
    public static void MapQueueEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/queue", () =>
            Results.Problem(
                statusCode: StatusCodes.Status501NotImplemented,
                title: "Personnel queue is not ready",
                detail: "Personnel authentication and queue data integration are pending.",
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "personnel_queue_not_ready"
                }))
            .RequireAuthorization(Policies.Supervisor);
    }
}
