namespace ClaimFlow.Api.Models;

/// <summary>A company that owns vehicles or holds policies; its mobile receives Option B OTPs (BR-ID-02, BR-ID-06).</summary>
public class Company
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string RegistrationNumber { get; set; }
    public required string Mobile { get; set; }
}