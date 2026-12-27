using ClaimFlow.Api.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

public class PersonnelServiceRegistrationTests
{
    [Fact]
    public void DemoRepositoryIsRegisteredOnceAndSharedAcrossRequests()
    {
        using var factory = new WebApplicationFactory<Program>();

        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();

        var first = Assert.Single(
            firstScope.ServiceProvider
                .GetServices<PersonnelDemoRepository>());

        var second = Assert.Single(
            secondScope.ServiceProvider
                .GetServices<PersonnelDemoRepository>());

        Assert.Same(first, second);
    }
}