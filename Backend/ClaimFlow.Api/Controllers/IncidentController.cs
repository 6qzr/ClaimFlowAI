using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// The incident draft endpoints from the T2 contract (docs/design/t2-incident-contracts.md).
// The [ProducesResponseType] lines tell the OpenAPI document (and /swagger) the real status
// codes; without them it guesses 200 for everything.
[ApiController]
[SignedIn]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[Route("api/incidents/drafts")]
public class IncidentController(IncidentService incidents, ComponentSuggestionService suggestions) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DraftResponse>> Create()
    {
        var draft = await incidents.CreateDraftAsync();
        return CreatedAtAction(nameof(Get), new { id = draft.Id }, draft);
    }

    // The signed-in customer's open drafts, most recent first. An empty list is a normal
    // answer (nothing to continue), so this never returns 404.
    [HttpGet]
    [ProducesResponseType<List<DraftSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DraftSummary>>> List() => await incidents.ListDraftsAsync();

    [HttpGet("{id:guid}")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> Get(Guid id)
    {
        var draft = await incidents.GetDraftAsync(id);
        return draft == null ? NotFound() : Ok(draft);
    }

    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> AddMessage(Guid id, AddMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return Problem("The message is empty.", statusCode: StatusCodes.Status400BadRequest);
        }

        var draft = await incidents.AddMessageAsync(id, request.Text);
        return draft == null ? NotFound() : StatusCode(StatusCodes.Status201Created, draft);
    }

    [HttpPut("{id:guid}/facts/{name}")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> SetFact(Guid id, string name, SetFactRequest request)
    {
        if (!IncidentService.FactNames.Contains(name))
        {
            return Problem($"'{name}' is not a fact of the incident draft.", statusCode: StatusCodes.Status400BadRequest);
        }

        // Checked here too, not only in the chat: anyone can call the API directly (BR-INC-09).
        if (name == "incident_date" && !string.IsNullOrWhiteSpace(request.Value)
            && IncidentService.IncidentDateProblem(request.Value, IncidentService.TodayInMuscat()) is { } problem)
        {
            return Problem(problem, statusCode: StatusCodes.Status400BadRequest);
        }

        var draft = await incidents.SetFactAsync(id, name, request.Value);
        return draft == null ? NotFound() : Ok(draft);
    }

    // The customer's own open claims that may be the same incident (BR-INC-05). An empty list is
    // the normal answer; the web app shows an alert only when there is something in it.
    [HttpGet("{id:guid}/possible-duplicates")]
    [ProducesResponseType<List<PossibleDuplicateResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PossibleDuplicateResponse>>> PossibleDuplicates(Guid id)
    {
        var duplicates = await incidents.FindPossibleDuplicatesAsync(id);
        return duplicates == null ? NotFound() : Ok(duplicates);
    }

    // What the policy on the incident date may not cover among the chosen components (BR-COV-06).
    [HttpGet("{id:guid}/coverage")]
    [ProducesResponseType<CoverageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoverageResponse>> Coverage(Guid id)
    {
        var coverage = await incidents.CheckCoverageAsync(id);
        return coverage == null ? NotFound() : Ok(coverage);
    }

    // The categories a customer can choose as components: T5's list, switched-on ones only.
    [HttpGet("/api/incidents/categories")]
    [ProducesResponseType<List<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoryResponse>>> ListCategories() => await incidents.ListCategoriesAsync();

    // BR-INC-08: which categories the AI thinks fit the description. Advice only: the customer
    // still taps each one. When the AI can't answer, 200 with available: false (never an error).
    [HttpPost("{id:guid}/component-suggestions")]
    [ProducesResponseType<ComponentSuggestionsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ComponentSuggestionsResponse>> SuggestComponents(Guid id)
    {
        var (outcome, response) = await suggestions.SuggestAsync(id);
        return outcome switch
        {
            ComponentSuggestionService.Outcome.NotFound => NotFound(),
            ComponentSuggestionService.Outcome.NoDescription =>
                Problem("Describe what happened first.", statusCode: StatusCodes.Status409Conflict),
            _ => Ok(response),
        };
    }

    // What was damaged (BR-INC-04). The list replaces the previous one.
    [HttpPut("{id:guid}/components")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> SetComponents(Guid id, SetComponentsRequest request)
    {
        var codes = request.CategoryCodes ?? [];
        var active = (await incidents.ListCategoriesAsync()).Select(c => c.Code);
        if (IncidentService.ComponentsProblem(codes, active) is { } problem)
        {
            return Problem(problem, statusCode: StatusCodes.Status400BadRequest);
        }

        var draft = await incidents.SetComponentsAsync(id, codes);
        return draft == null ? NotFound() : Ok(draft);
    }

    // Which car it was. After Option A this also picks the policy covering that car on the incident date.
    [HttpPut("{id:guid}/vehicle")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> SetVehicle(Guid id, SetVehicleRequest request)
    {
        var draft = await incidents.SetVehicleAsync(id, request.VehicleId);
        return draft == null ? NotFound() : Ok(draft);
    }

    // Option A: the customer picks one of their policies. Option B's draft already has its one.
    [HttpPut("{id:guid}/policy")]
    [ProducesResponseType<DraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftResponse>> SetPolicy(Guid id, SetPolicyRequest request)
    {
        var draft = await incidents.SetPolicyAsync(id, request.PolicyId);
        return draft == null ? NotFound() : Ok(draft);
    }
}
