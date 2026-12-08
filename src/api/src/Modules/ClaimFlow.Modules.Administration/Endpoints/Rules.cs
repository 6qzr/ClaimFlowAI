using System.Globalization;
using System.Text.RegularExpressions;
using ClaimFlow.Modules.Administration.Persistence;

namespace ClaimFlow.Modules.Administration.Endpoints;

public sealed record ChecklistItem(string Type, int MinFiles, int MaxFiles);

/// <summary>Validation and checklist logic, kept apart from the endpoints so it is testable without a database.</summary>
public static partial class Rules
{
    public const string ReminderDay = "info_request.reminder_day";
    public const string MaxDays = "info_request.max_days";

    private static readonly string[] Roles =
        ["supervisor", "senior-supervisor", "department-officer", "administrator", "management-viewer"];

    private static readonly string[] Days = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];
    private static readonly string[] FileTypes = ["pdf", "jpeg", "png"];

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    private static partial Regex Code();

    public static bool IsCode(string? code) => code is not null && Code().IsMatch(code);

    /// <summary>A department officer has exactly one department; every other role has none.</summary>
    public static bool IsStaffAssignment(string? role, string? departmentCode) =>
        Roles.Contains(role) && (role == "department-officer") == (departmentCode is not null);

    /// <summary>Only seeded keys are accepted, each with its own type and range.</summary>
    public static bool IsSettingValue(string key, string? value) => value is not null && key switch
    {
        "escalation.unassigned_working_days" or "escalation.review_working_days"
            or "info_request.max_days" or "info_request.reminder_day"
            or "upload.max_file_mb" or "upload.max_files_per_claim" => IsWhole(value, 1, 365),
        "notification.max_retries" => IsWhole(value, 0, 10),
        "calendar.working_days" => IsList(value, Days),
        "upload.allowed_types" => IsList(value, FileTypes),
        "classification.min_confidence" =>
            double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) && d is >= 0 and <= 1,
        _ => false,
    };

    /// <summary>BR-WF-05: changing either value must not put the reminder after the deadline.</summary>
    public static bool IsReminderInTime(string key, string value, string other)
    {
        var (reminder, max) = key == ReminderDay ? (value, other) : (other, value);
        return int.Parse(reminder, CultureInfo.InvariantCulture) <= int.Parse(max, CultureInfo.InvariantCulture);
    }

    /// <summary>One checklist for several categories: a shared document is asked for once.</summary>
    public static ChecklistItem[] Combine(IEnumerable<DocumentRule> rules) =>
        [.. rules.GroupBy(r => r.DocumentTypeCode)
            .Select(g => new ChecklistItem(g.Key, g.Max(r => r.MinFiles), g.Max(r => r.MaxFiles)))
            .OrderBy(i => i.Type, StringComparer.Ordinal)];

    private static bool IsWhole(string value, int min, int max) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max;

    private static bool IsList(string value, string[] allowed)
    {
        var items = value.Split(',');
        return items.All(allowed.Contains) && items.Distinct().Count() == items.Length;
    }
}
