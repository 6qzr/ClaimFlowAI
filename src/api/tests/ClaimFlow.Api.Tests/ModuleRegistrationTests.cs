using ClaimFlow.SharedKernel.Modules;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

/// <summary>Every work package has exactly one module, with its owner and its own route prefix.</summary>
public sealed class ModuleRegistrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void Each_trainee_owns_exactly_one_module_with_a_unique_prefix()
    {
        var modules = factory.Services.GetServices<IModule>().ToList();

        Assert.Equal(["T1", "T2", "T3", "T4", "T5"], modules.Select(m => m.Owner).Order());
        Assert.Equal(modules.Count, modules.Select(m => m.RoutePrefix).Distinct().Count());
    }
}
