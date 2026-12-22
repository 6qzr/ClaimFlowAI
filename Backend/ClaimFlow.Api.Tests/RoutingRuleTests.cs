using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Tests;

public class RoutingRuleTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public RoutingRuleTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    [Theory]
    [InlineData("theft", "general_review", 200)]
    [InlineData("theft", "no_such_department", 400)]
    [InlineData("no_such_code", "general_review", 404)]
    public async Task Changes_the_department(string code, string department, int expected)
    {
        var controller = new RulesController(NewContext());

        var result = await controller.SaveRoutingRule(code, new RoutingRuleRequest(department));

        Assert.Equal(expected, ((IStatusCodeActionResult)result).StatusCode);
    }
}
