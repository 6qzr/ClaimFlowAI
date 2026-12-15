using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Models;

// One message in the incident conversation, kept so nothing the customer said is lost.
public class IncidentMessage
{
    public Guid Id { get; set; }

    public Guid ClaimId { get; set; }

    // Filled in by EF Core when the message is loaded.
    public Claim Claim { get; set; } = null!;

    // Position in the conversation: 1, 2, 3...
    public int Seq { get; set; }

    public MessageAuthor Author { get; set; }

    public string Text { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
