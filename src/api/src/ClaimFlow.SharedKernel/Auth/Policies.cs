using Microsoft.AspNetCore.Authorization;

namespace ClaimFlow.SharedKernel.Auth;

/// <summary>
/// The named authorization policies of the access-roles spec (foundation task 2.7b). A module puts one on
/// its route group, for example <c>group.RequireAuthorization(Policies.Customer)</c>. Every endpoint
/// without a policy still needs a valid token (default deny); only <c>AllowAnonymous()</c> opts out, for
/// health checks and sign-in steps.
/// </summary>
public static class Policies
{
    /// <summary>customer-full or customer-policy-only. Filter claims with <see cref="ClaimScope.VisibleTo"/>.</summary>
    public const string Customer = "customer";

    /// <summary>supervisor or senior-supervisor. Which queue each one sees is the personnel module's check.</summary>
    public const string Supervisor = "supervisor";

    /// <summary>A department officer. The token's department limits which components it reaches.</summary>
    public const string DepartmentOfficer = "department-officer";

    /// <summary>Configuration, users and departments; never a claim or component transition.</summary>
    public const string Administrator = "administrator";

    /// <summary>Aggregated reports, read only: put it on GET endpoints only.</summary>
    public const string ManagementViewer = "management-viewer";

    /// <summary>The AI service: the read endpoints its tools need and the AI-result writes.</summary>
    public const string AiService = "ai-service";

    internal static AuthorizationBuilder AddPlatformPolicies(this AuthorizationBuilder authorization) => authorization
        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
        .AddPolicy(Customer, p => p.RequireRole(Roles.CustomerFull, Roles.CustomerPolicyOnly).RequireClaim(TokenClaims.Scope))
        .AddPolicy(Supervisor, p => p.RequireRole(Roles.Supervisor, Roles.SeniorSupervisor))
        .AddPolicy(DepartmentOfficer, p => p.RequireRole(Roles.DepartmentOfficer).RequireClaim(TokenClaims.Department))
        .AddPolicy(Administrator, p => p.RequireRole(Roles.Administrator))
        .AddPolicy(ManagementViewer, p => p.RequireRole(Roles.ManagementViewer))
        .AddPolicy(AiService, p => p.RequireRole(Roles.AiService));
}
