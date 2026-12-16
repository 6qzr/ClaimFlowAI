namespace ClaimFlow.Api.Models;

/// <summary>One OTP code: only its hash is stored, it expires after 5 minutes and allows 3 attempts (BR-ID-03).</summary>
public class OtpChallenge
{
    public Guid Id { get; set; }
    public required string Method { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? PolicyId { get; set; } 
    public required string Mobile { get; set; }
    public required string CodeHash { get; set; }
    public required string Status { get; set; }
    public int Attempts { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
}