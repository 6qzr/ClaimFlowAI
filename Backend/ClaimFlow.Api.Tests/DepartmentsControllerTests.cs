using ClaimFlow.Api.Controllers;

namespace ClaimFlow.Api.Tests;

public class DepartmentsControllerTests
{
    [Theory]
    [InlineData("vehicle_assessment", true)]
    [InlineData("roadside", true)]
    [InlineData("Vehicle", false)]
    [InlineData("vehicle assessment", false)]
    [InlineData("", false)]
    public void Checks_codes(string code, bool expected)
    {
        Assert.Equal(expected, DepartmentsController.IsValidCode(code));
    }
}
