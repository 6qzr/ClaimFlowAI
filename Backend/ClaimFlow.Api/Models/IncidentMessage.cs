using ClaimFlow.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Models;

// One message in the incident conversation, kept so nothing the customer said is lost.
// Each position is used once, so two requests at the same moment can't both save message 5.
[Index(nameof(ClaimId), nameof(Seq), IsUnique = true)]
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
