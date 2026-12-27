namespace ClaimFlow.Api.Models;

// Something that happened to a claim. The sender picks the Id, so a repeat is easy to spot.
public class ClaimEvent
{
    public Guid Id { get; set; }

    public required string Type { get; set; }

    public Guid ClaimId { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }
}
