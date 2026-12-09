using ClaimFlow.Modules.Administration.Endpoints;
using ClaimFlow.Modules.Administration.Persistence;

namespace ClaimFlow.Api.Tests;

public sealed class AdministrationRulesTests
{
    [Theory]
    [InlineData("department-officer", "general_review", true)]
    [InlineData("department-officer", null, false)]
    [InlineData("administrator", null, true)]
    [InlineData("administrator", "general_review", false)]
    [InlineData("customer-full", null, false)]
    public void Only_officers_belong_to_a_department(string role, string? department, bool valid) =>
        Assert.Equal(valid, Rules.IsStaffAssignment(role, department));

    [Theory]
    [InlineData("notification.max_retries", "3", true)]
    [InlineData("notification.max_retries", "-1", false)]
    [InlineData("calendar.working_days", "sun,mon", true)]
    [InlineData("calendar.working_days", "sun,sun", false)]
    [InlineData("upload.allowed_types", "pdf,exe", false)]
    [InlineData("classification.min_confidence", "0.6", true)]
    [InlineData("classification.min_confidence", "6", false)]
    [InlineData("made.up_key", "1", false)]
    public void Settings_accept_only_known_keys_and_valid_values(string key, string value, bool valid) =>
        Assert.Equal(valid, Rules.IsSettingValue(key, value));

    [Theory]
    [InlineData(Rules.ReminderDay, "7", "14", true)]
    [InlineData(Rules.ReminderDay, "20", "14", false)]
    [InlineData(Rules.MaxDays, "5", "7", false)]
    [InlineData(Rules.MaxDays, "7", "7", true)]
    public void The_reminder_is_never_after_the_deadline(string key, string value, string other, bool valid) =>
        Assert.Equal(valid, Rules.IsReminderInTime(key, value, other));

    [Fact]
    public void A_document_shared_by_two_categories_is_asked_for_once()
    {
        var combined = Rules.Combine(
        [
            new() { CategoryCode = "windscreen", DocumentTypeCode = "damage_photo", MinFiles = 1, MaxFiles = 10 },
            new() { CategoryCode = "fire", DocumentTypeCode = "damage_photo", MinFiles = 2, MaxFiles = 10 },
        ]);

        Assert.Equal(new ChecklistItem("damage_photo", 2, 10), Assert.Single(combined));
    }
}
