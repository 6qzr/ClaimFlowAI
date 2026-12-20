using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ClaimFlow.Modules.Administration.Endpoints;

// What the caller sends us
public sealed record EventRequest(string? Type, Guid ClaimId);

internal static class EventEndpoints
{
    // Event types we accept. Replace with the names from the contract.
    private static readonly string[] AllowedTypes = ["claim.submitted", "claim.info_requested", "claim.decided"];

    public static void MapEvents(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/events", (EventRequest request) =>
        {
            // 1. check the type
            if (request.Type == null || !AllowedTypes.Contains(request.Type))
            {
                return Results.BadRequest("Unknown event type.");
            }

            // 2. check the claim id
            if (request.ClaimId == Guid.Empty)
            {
                return Results.BadRequest("Claim id is required.");
            }

            // 3. stub: we do not save anything yet, we just send back what we got
            var result = new
            {
                eventId = Guid.NewGuid(),
                type = request.Type,
                claimId = request.ClaimId,
                createdAt = DateTimeOffset.UtcNow,
            };
            return Results.Accepted(value: result);
        });
    }
}
