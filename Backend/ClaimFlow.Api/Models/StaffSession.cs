using System.Text.Json.Serialization;

namespace ClaimFlow.Api.Models;

public class StaffSession
{
    [JsonIgnore]
    public required string TokenHash { get; set; }

    public Guid StaffUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}