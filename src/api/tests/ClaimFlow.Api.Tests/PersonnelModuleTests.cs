using ClaimFlow.Modules.Personnel;

namespace ClaimFlow.Api.Tests;

public sealed class PersonnelModuleTests
{
    [Fact]
    public void Personnel_module_has_correct_name()
    {
        var module = new PersonnelModule();

        Assert.Equal("Personnel", module.Name);
    }

    [Fact]
    public void Personnel_module_has_correct_owner()
    {
        var module = new PersonnelModule();

        Assert.Equal("T4", module.Owner);
    }

    [Fact]
    public void Personnel_module_has_correct_route_prefix()
    {
        var module = new PersonnelModule();

        Assert.Equal("personnel", module.RoutePrefix);
    }
}
