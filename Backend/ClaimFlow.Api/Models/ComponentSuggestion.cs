namespace ClaimFlow.Api.Models;

// What the AI suggested for a draft's description (BR-INC-08), and what the customer then kept.
// Every allowed code is stored with its confidence, including those below the threshold, so the
// threshold can be tuned later from real answers.
public class ComponentSuggestion
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    public Claim Claim { get; set; } = null!;

    // The description the AI saw: the same text again reuses this answer instead of asking again.
    public string Description { get; set; } = "";

    // The LiteLLM alias that answered, e.g. "claimflow".
    public string Model { get; set; } = "";

    // classification.min_confidence when the answer arrived.
    public decimal Threshold { get; set; }

    public List<SuggestedCode> Scores { get; set; } = [];

    // The suggested codes (at or above the threshold) the customer chose; null until they choose.
    public List<string>? Accepted { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public class SuggestedCode
{
    public string Code { get; set; } = "";

    public decimal Confidence { get; set; }
}
