using System.Text.Json.Serialization;

namespace ClaimFlow.Api.Models;

public class StaffCredential
{
    public Guid StaffUserId { get; set; }

    [JsonIgnore]
    public required string PasswordHash { get; set; }
}