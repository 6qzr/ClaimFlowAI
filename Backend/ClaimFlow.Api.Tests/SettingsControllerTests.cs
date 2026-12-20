using ClaimFlow.Api.Controllers;

namespace ClaimFlow.Api.Tests;

public class SettingsControllerTests
{
    [Theory]
    [InlineData("notification.max_retries", "3", true)]
    [InlineData("notification.max_retries", "abc", false)]
    [InlineData("notification.max_retries", "0", false)]
    [InlineData("classification.min_confidence", "0.6", true)]
    [InlineData("classification.min_confidence", "2", false)]
    [InlineData("upload.allowed_types", "pdf,png", true)]
    [InlineData("upload.allowed_types", "exe", false)]
    public void Checks_values(string key, string value, bool expected)
    {
        Assert.Equal(expected, SettingsController.IsValid(key, value));
    }
}
