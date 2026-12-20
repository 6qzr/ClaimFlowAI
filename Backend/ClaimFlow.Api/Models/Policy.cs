namespace ClaimFlow.Api.Models;

/// <summary>The insurance contract; its number never changes, and everything that can change lives on a version (BR-POL-01).</summary>
public class Policy
{
    public Guid Id { get; set; }
    public required string PolicyNumber { get; set; }
    public Guid? PolicyholderCustomerId { get; set; }
    public Guid? PolicyholderCompanyId { get; set; }
}