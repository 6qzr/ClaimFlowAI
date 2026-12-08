namespace ClaimFlow.Modules.Administration.Persistence;

/// <summary>A configurable list entry. Other modules store its code, so rows are deactivated, never deleted.</summary>
public abstract class CodedEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class Department : CodedEntity;

public sealed class Product : CodedEntity;

public sealed class ClaimCategory : CodedEntity;

public sealed class DocumentType
{
    public required string Code { get; set; }
    public required string Name { get; set; }
}

/// <summary>How many files of one document type a claim category needs.</summary>
public sealed class DocumentRule
{
    public required string CategoryCode { get; set; }
    public required string DocumentTypeCode { get; set; }
    public int MinFiles { get; set; }
    public int MaxFiles { get; set; }
}

/// <summary>The department for one category, or for one evidence or verification flag.</summary>
public sealed class RoutingRule
{
    public Guid Id { get; set; }
    public string? CategoryCode { get; set; }
    public string? Flag { get; set; }
    public required string DepartmentCode { get; set; }
}

public sealed class StaffUser
{
    public Guid Id { get; set; }
    public required string Username { get; set; }
    public required string DisplayName { get; set; }
    public required string Role { get; set; }
    public string? DepartmentCode { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Setting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>One message in a customer's simulated inbox.</summary>
public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public required string EventType { get; set; }
    public Guid ClaimId { get; set; }
    // shortcut: text until T1 publishes the customer ID type, change in a later migration.
    public required string RecipientId { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

/// <summary>The delivery log: one row per try.</summary>
public sealed class DeliveryAttempt
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public int AttemptNo { get; set; }
    public required string Outcome { get; set; }
    public string? ErrorCode { get; set; }
    public DateTimeOffset AttemptedAt { get; set; }
}
