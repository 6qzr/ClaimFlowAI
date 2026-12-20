namespace ClaimFlow.Api.Models;

/// <summary>A person allowed to drive the vehicle during one policy version (BR-ID-06).</summary>
public class PolicyVersionDriver
{
    public Guid Id { get; set; }
    public Guid PolicyVersionId { get; set; }
    public Guid CustomerId { get; set; }
}