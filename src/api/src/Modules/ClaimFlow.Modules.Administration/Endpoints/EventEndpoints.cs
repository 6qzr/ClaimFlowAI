using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace ClaimFlow.Modules.Administration.Endpoints;

public record EventRequest(string Type, Guid ClaimId);

internal static class EventEndpoints
{
    public static void MapEvents(this IEndpointRouteBuilder endpoints)
    {
        // Stub: we do not save anything, we just answer "accepted".
        endpoints.MapPost("/events", (EventRequest request) =>
        {
            if (string.IsNullOrWhiteSpace(request.Type))
                return Results.BadRequest("Type is required.");

            return Results.Accepted(value: new { eventId = Guid.NewGuid(), request.Type, request.ClaimId });
        });
    }
}
