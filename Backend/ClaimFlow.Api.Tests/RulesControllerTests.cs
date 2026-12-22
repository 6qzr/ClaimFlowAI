using ClaimFlow.Api.Controllers;

namespace ClaimFlow.Api.Tests;

public class RulesControllerTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2, 10, true)]
    [InlineData(0, 1, false)]
    [InlineData(3, 2, false)]
    public void Checks_file_counts(int min, int max, bool expected)
    {
        Assert.Equal(expected, RulesController.IsValidFileCount(min, max));
    }
}
