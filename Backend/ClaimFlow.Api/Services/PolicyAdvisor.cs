using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ClaimFlow.Api.Services;

// What the .NET API tells the AI service about the policy: facts from the policy record only,
// never who the customer is (docs/design/t2-policy-assistant.md, section 4).
public record PolicyFacts(string ProductCode, bool InForceToday, DateOnly StartDate, DateOnly EndDate, decimal InsuredValue);

public record AdvisorCitation(string ChunkId, string Clause, string Title, string Quote);

public record PolicyAdvice(string Status, string Answer, List<AdvisorCitation> Citations, string? Model);

// Asks the AI service's policy assistant. Null when it can't answer: down, slow (15 seconds) or
// an unusable reply. The caller turns that into status "unavailable", never an error.
public interface IPolicyAdvisor
{
    Task<PolicyAdvice?> AskAsync(string question, PolicyFacts policy);
}

public class AiServicePolicyAdvisor(HttpClient http, ILogger<AiServicePolicyAdvisor> log) : IPolicyAdvisor
{
    private static readonly string[] Statuses = ["answered", "unknown", "out_of_scope"];

    public async Task<PolicyAdvice?> AskAsync(string question, PolicyFacts policy)
    {
        try
        {
            var response = await http.PostAsJsonAsync("/policy-assistant/answer", new { question, policy });
            if (!response.IsSuccessStatusCode)
            {
                log.LogWarning("AI service answered {Status} for a policy question.", (int)response.StatusCode);
                return null;
            }
            var advice = await response.Content.ReadFromJsonAsync<PolicyAdvice>();
            return advice != null && Statuses.Contains(advice.Status) && advice.Citations != null ? advice : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            log.LogWarning("AI service unavailable for a policy question: {Message}", error.Message);
            return null;
        }
    }
}
