namespace ClaimFlow.SharedKernel.Auth;

/// <summary>The roles of the access-roles spec. Every token carries exactly one (design D5).</summary>
public static class Roles
{
    public const string CustomerFull = "customer-full";
    public const string CustomerPolicyOnly = "customer-policy-only";
    public const string Supervisor = "supervisor";
    public const string SeniorSupervisor = "senior-supervisor";
    public const string DepartmentOfficer = "department-officer";
    public const string Administrator = "administrator";
    public const string ManagementViewer = "management-viewer";
    public const string AiService = "ai-service";

    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        CustomerFull, CustomerPolicyOnly, Supervisor, SeniorSupervisor,
        DepartmentOfficer, Administrator, ManagementViewer, AiService,
    };

    /// <summary>Customer tokens are limited to one customer (full) or one policy (policy-only).</summary>
    public static bool IsCustomer(string role) => role is CustomerFull or CustomerPolicyOnly;
}

/// <summary>The claim names inside a ClaimFlow token.</summary>
public static class TokenClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    /// <summary>The customer ID (customer-full) or the policy ID (customer-policy-only).</summary>
    public const string Scope = "scope";
    /// <summary>The department code of a department officer, for example <c>vehicle_assessment</c>.</summary>
    public const string Department = "department";
}
