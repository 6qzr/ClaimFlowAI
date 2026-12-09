using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ClaimFlow.Modules.Incidents.Endpoints;

// Task 1.2 (#15): every draft endpoint of the design, answering with one fixed sample draft.
// Nothing is stored yet (task 2.1). Input checks and error codes are already the real ones.
// shortcut: no session-scope check yet. Task 2.1 adds it once the role policies (foundation
// task 2.7b) exist; until then any other draft ID simply answers 404, as the spec wants.
internal static partial class DraftEndpoints
{
    public static void MapDraftEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var drafts = endpoints.MapGroup("/drafts");

        drafts.MapPost("/", (StartDraftRequest request) =>
            request.VehicleId is null || request.PolicyId is null
                ? Invalid("vehicleId", "The vehicle and the policy are both required.")
                : Results.Created($"/api/incidents/drafts/{SampleDraft.Id}", SampleDraft.Summary()));

        // The chat asks this after verification to offer "resume your report?" (BR-INC-01).
        drafts.MapGet("/", (bool? open) =>
            Results.Ok(new[] { new OpenDraft(SampleDraft.Id, "Draft", SampleDraft.LastActivityAt) }));

        drafts.MapGet("/{id:guid}", (Guid id) =>
            id == SampleDraft.Id ? Results.Ok(SampleDraft.Summary()) : Results.NotFound());

        drafts.MapPost("/{id:guid}/messages", (Guid id, MessageRequest request) =>
            id != SampleDraft.Id ? Results.NotFound()
            : string.IsNullOrWhiteSpace(request.Text) ? Invalid("text", "Write what happened.")
            : Results.Ok(SampleDraft.Turn()));

        // A customer correction is stored as written, confirmed, with source customer (BR-INC-03).
        drafts.MapPut("/{id:guid}/facts/{name}", (Guid id, string name, FactRequest request) =>
            id != SampleDraft.Id ? Results.NotFound()
            : !SnakeCase().IsMatch(name) ? Invalid("name", "Use lowercase letters, digits and underscores.")
            : string.IsNullOrWhiteSpace(request.Value) ? Invalid("value", "The value is required.")
            : Results.Ok(new FactDto(name, request.Value, "confirmed", "customer", null, null)));

        drafts.MapPost("/{id:guid}/classification", (Guid id) =>
            id == SampleDraft.Id ? Results.Ok(SampleDraft.Suggestions) : Results.NotFound());

        // Only configured categories, each at most once (BR-INC-04).
        drafts.MapPut("/{id:guid}/components", (Guid id, ComponentsRequest request) =>
        {
            if (id != SampleDraft.Id) return Results.NotFound();
            if (request.Categories is null) return Invalid("categories", "The list of categories is required.");

            var unknown = request.Categories.Where(c => !SampleDraft.Categories.Contains(c)).ToList();
            return unknown.Count > 0
                ? Problem(StatusCodes.Status400BadRequest, "invalid_category", "These categories are not configured.", unknown)
                : Results.Ok(SampleDraft.Summary(request.Categories.Distinct().ToList()));
        });

        // The sample draft is not complete yet, so confirming it shows the BR-INC-06 refusal.
        drafts.MapPost("/{id:guid}/confirm", (Guid id) =>
            id != SampleDraft.Id ? Results.NotFound()
            : Problem(StatusCodes.Status409Conflict, "incident_incomplete",
                "The report needs more before documents.", SampleDraft.MissingToConfirm));
    }

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    private static partial Regex SnakeCase();

    private static IResult Invalid(string field, string message) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [field] = [message] },
        extensions: new Dictionary<string, object?> { ["code"] = "validation_failed" });

    /// <summary>The foundation problem format with a code and the fields or values it is about.</summary>
    private static IResult Problem(int status, string code, string title, IReadOnlyList<string> items) =>
        Results.Problem(statusCode: status, title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code, ["items"] = items });
}
