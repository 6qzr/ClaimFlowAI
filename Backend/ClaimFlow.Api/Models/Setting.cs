using System.ComponentModel.DataAnnotations;

namespace ClaimFlow.Api.Models;

public class Setting
{
    [Key]
    public required string Key { get; set; }

    public required string Value { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
