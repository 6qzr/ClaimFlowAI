namespace ClaimFlow.Api.Models;

// A question to the policy assistant and its answer (docs/design/t2-policy-assistant.md).
// Subject is who asked: "customer:{id}" after Option A, "policy:{id}" after Option B.
public class PolicyQuestion
{
    public Guid Id { get; set; }

    public string Subject { get; set; } = "";

    public Guid PolicyId { get; set; }

    public string Question { get; set; } = "";

    // answered, unknown, out_of_scope or unavailable.
    public string Status { get; set; } = "";

    public string Answer { get; set; } = "";

    // The policy_chunks rows the answer cites (the AI service's clause index).
    public List<string> CitedChunkIds { get; set; } = [];

    public string? Model { get; set; }

    public DateTimeOffset AskedAt { get; set; }
}
