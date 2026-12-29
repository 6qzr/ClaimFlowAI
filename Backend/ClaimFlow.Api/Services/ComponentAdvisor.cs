using System.Net.Http.Json;

namespace ClaimFlow.Api.Services;

// The AI service's answer: allowed codes with a confidence from 0 to 1, and the model alias.
public record AdvisorAnswer(IReadOnlyList<AdvisorScore> Suggestions, string Model);

public record AdvisorScore(string Code, decimal Confidence);

// Asks the AI service which categories fit a description (docs/design/ai-service.md).
// Returns null when the AI can't answer: down, slow, or an unusable reply. Callers then carry on
// without advice, so the customer never sees an error because of the AI (BR-INC-08).
public interface IComponentAdvisor
{
    Task<AdvisorAnswer?> SuggestAsync(string description, IReadOnlyList<(string Code, string Name)> categories);
}

public class AiServiceAdvisor(HttpClient http, ILogger<AiServiceAdvisor> log) : IComponentAdvisor
{
    public async Task<AdvisorAnswer?> SuggestAsync(string description, IReadOnlyList<(string Code, string Name)> categories)
    {
        try
        {
            var response = await http.PostAsJsonAsync("/suggest-components", new
            {
                description,
                categories = categories.Select(c => new { code = c.Code, name = c.Name }),
            });
            if (!response.IsSuccessStatusCode)
            {
                log.LogWarning("AI service answered {Status} for a component suggestion.", (int)response.StatusCode);
                return null;
            }
            var answer = await response.Content.ReadFromJsonAsync<AdvisorAnswer>();
            return answer?.Suggestions == null ? null : answer;
        }
        // Timeout (TaskCanceledException), network or JSON problems: no advice, no error.
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            log.LogWarning("AI service unavailable for a component suggestion: {Message}", error.Message);
            return null;
        }
    }
}
