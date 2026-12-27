using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Models;

// One message in a customer's mock inbox. No real SMS or email is sent (BR-NOT-01).
// The unique index stops the same event notifying the same person twice (BR-NOT-02).
[Index(nameof(EventId), nameof(RecipientId), IsUnique = true)]
public class Notification
{
    public Guid Id { get; set; }

    public Guid EventId { get; set; }

    public Guid ClaimId { get; set; }

    // Same value as Claim.ReporterId
    public required string RecipientId { get; set; }

    public required string Title { get; set; }

    public required string Body { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
