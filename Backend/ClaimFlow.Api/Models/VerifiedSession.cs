namespace ClaimFlow.Api.Models;

/// <summary>A verified customer and what they may see; it expires after 30 minutes without activity (BR-ID-01, BR-ID-02, BR-ID-04).</summary>
public class VerifiedSession
{
    public Guid Id { get; set; }
    public required string Role { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PolicyId { get; set; } 
    public required DateTimeOffset CreatedAt { get; set; }
    public required DateTimeOffset LastActivityAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public required string VerificationStatus { get; set; }
    public string? Flags { get; set; }
}