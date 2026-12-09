using ClaimFlow.Modules.Personnel.Contracts;
using ClaimFlow.SharedKernel.Auth;

namespace ClaimFlow.Modules.Personnel.Services;

internal sealed class PersonnelTokenService(TokenService tokens)
{
    internal LoginResponse IssueForVerifiedStaff(
        string staffId,
        string role,
        TimeSpan sessionLength,
        string? departmentCode = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(staffId);

        if (role is not (
            Roles.Supervisor or
            Roles.SeniorSupervisor or
            Roles.DepartmentOfficer))
        {
            throw new ArgumentException(
                "Invalid personnel role.", nameof(role));
        }

        var issuedToken = tokens.Issue(new TokenRequest(
            Subject: staffId,
            Role: role,
            Lifetime: sessionLength,
            Department: departmentCode));

        return new LoginResponse(
            issuedToken.Token,
            issuedToken.ExpiresAt);
    }
}
