using System.Globalization;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// BR-INC-08: after the customer describes what happened, the AI may suggest categories.
// Contract: docs/design/t2-incident-contracts.md ("Component suggestions").
// The suggestion is advice: nothing is added to the draft until the customer taps it.
public class ComponentSuggestionService(IIncidentRepository drafts, ICurrentCustomer customer, IComponentAdvisor advisor)
{
    public const string ThresholdSetting = "classification.min_confidence";
    public const decimal DefaultThreshold = 0.6m;
    public const int MaxShown = 3;

    public enum Outcome { Ok, NotFound, NoDescription }

    public async Task<(Outcome, ComponentSuggestionsResponse?)> SuggestAsync(Guid id)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, DateTimeOffset.UtcNow.AddDays(-IncidentService.ExpiryDays));
        if (claim == null)
        {
            return (Outcome.NotFound, null);
        }
        // The description comes from the draft, never from the request.
        var description = claim.Facts.SingleOrDefault(f => f.Name == "description")?.Value?.Trim();
        if (string.IsNullOrEmpty(description))
        {
            return (Outcome.NoDescription, null);
        }

        // "Other / uncertain" is never suggested: it stays at the end of the normal list.
        var categories = (await drafts.ListActiveCategoriesAsync())
            .Where(c => c.Code != IncidentService.OtherUncertain)
            .ToDictionary(c => c.Code, c => c.Name);
        // Read on every call, so a change in T5's admin page applies at once.
        var threshold = await ThresholdAsync();

        // The same description again reuses the saved answer instead of paying for it twice.
        var saved = await drafts.FindLatestSuggestionAsync(claim.Id);
        if (saved?.Description != description)
        {
            var answer = await advisor.SuggestAsync(description, categories.Select(c => (c.Key, c.Value)).ToList());
            if (answer == null)
            {
                return (Outcome.Ok, new ComponentSuggestionsResponse(false, []));
            }
            saved = new ComponentSuggestion
            {
                ClaimId = claim.Id,
                Description = description,
                Model = answer.Model,
                Threshold = threshold,
                Scores = Allowed(answer.Suggestions, categories.Keys),
                CreatedAt = DateTimeOffset.UtcNow,
            };
            drafts.AddSuggestion(saved);
            await drafts.SaveChangesAsync();
        }

        var shown = saved.Scores
            .Where(s => s.Confidence >= threshold && categories.ContainsKey(s.Code))
            .OrderByDescending(s => s.Confidence)
            .Take(MaxShown)
            .Select(s => new SuggestedComponent(s.Code, categories[s.Code], s.Confidence))
            .ToList();
        return (Outcome.Ok, new ComponentSuggestionsResponse(true, shown));
    }

    // The AI's answer is untrusted: only codes we offered, confidence clamped to 0..1,
    // and a code given twice keeps its highest confidence.
    public static List<SuggestedCode> Allowed(IEnumerable<AdvisorScore> scores, IEnumerable<string> offered)
    {
        var codes = offered.ToHashSet();
        return scores
            .Where(s => codes.Contains(s.Code))
            .GroupBy(s => s.Code)
            .Select(g => new SuggestedCode { Code = g.Key, Confidence = Math.Clamp(g.Max(s => s.Confidence), 0m, 1m) })
            .OrderByDescending(s => s.Confidence)
            .ToList();
    }

    private async Task<decimal> ThresholdAsync()
    {
        var value = await drafts.FindSettingAsync(ThresholdSetting);
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var threshold)
               && threshold is >= 0m and <= 1m
            ? threshold
            : DefaultThreshold;
    }
}
