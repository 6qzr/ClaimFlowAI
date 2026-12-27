using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests;

// [SignedIn] and SessionCustomer: the owner of drafts and documents comes from T1's session.
// Uses the seed data: Ahmed holds AMN-POL-0001; AMN-POL-0004 is the company's.
public class SignedInTests : IDisposable
{
    private static readonly Guid Ahmed = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid Policy4 = Guid.Parse("40000000-0000-0000-0000-000000000004");

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public SignedInTests()
    {
        connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => connection.Dispose();

    private ClaimFlowContext NewContext() =>
        new(new DbContextOptionsBuilder<ClaimFlowContext>().UseSqlite(connection).UseSnakeCaseNamingConvention().Options);

    private async Task<VerifiedSession> SaveSessionAsync(string role, Guid? customerId, Guid? policyId)
    {
        var now = DateTimeOffset.UtcNow;
        var session = new VerifiedSession
        {
            Id = Guid.NewGuid(),
            Role = role,
            CustomerId = customerId,
            PolicyId = policyId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddMinutes(30),
            VerificationStatus = "verified",
        };
        using var db = NewContext();
        db.VerifiedSessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    // Runs [SignedIn] for a request with this Authorization header, the way MVC would.
    private async Task<(AuthorizationFilterContext Context, SessionCustomer Customer)> RunFilterAsync(string header)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Authorization = header;
        var customer = new SessionCustomer(new PolicyService(new PolicyRepository(NewContext())), new VehicleService(new IdentityRepository(NewContext()), new PolicyRepository(NewContext())));
        http.RequestServices = new ServiceCollection()
            .AddSingleton(new CurrentSession(new IdentityRepository(NewContext()), new HttpContextAccessor { HttpContext = http }, TimeProvider.System))
            .AddSingleton(customer)
            .BuildServiceProvider();

        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), []);
        await new SignedInAttribute().OnAuthorizationAsync(context);
        return (context, customer);
    }

    [Fact]
    public async Task No_token_is_401_and_the_action_does_not_run()
    {
        var (context, _) = await RunFilterAsync("");

        Assert.IsType<UnauthorizedResult>(context.Result);
    }

    [Fact]
    public async Task Option_a_session_owns_as_the_customer()
    {
        var session = await SaveSessionAsync("customer-full", Ahmed, null);

        var (context, customer) = await RunFilterAsync($"Bearer {session.Id}");

        Assert.Null(context.Result);
        Assert.Equal($"customer:{Ahmed}", customer.Id);
        Assert.Null(customer.PolicyId);
        Assert.True(await customer.CanSeePolicyAsync(Policy1));
        Assert.False(await customer.CanSeePolicyAsync(Policy4));
    }

    [Fact]
    public async Task Option_b_session_owns_as_the_policy_and_sees_only_it()
    {
        var session = await SaveSessionAsync("customer-policy-only", null, Policy4);

        var (_, customer) = await RunFilterAsync($"Bearer {session.Id}");

        Assert.Equal($"policy:{Policy4}", customer.Id);
        Assert.Equal(Policy4, customer.PolicyId);
        Assert.False(await customer.CanSeePolicyAsync(Policy1));
    }

    [Fact]
    public void Asking_without_SignedIn_fails_loudly()
    {
        var customer = new SessionCustomer(new PolicyService(new PolicyRepository(NewContext())), new VehicleService(new IdentityRepository(NewContext()), new PolicyRepository(NewContext())));

        Assert.Throws<InvalidOperationException>(() => customer.Id);
    }
}
