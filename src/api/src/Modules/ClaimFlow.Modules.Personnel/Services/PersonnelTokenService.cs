using ClaimFlow.Modules.Personnel.Contracts;
using ClaimFlow.SharedKernel.Auth;

namespace ClaimFlow.Modules.Personnel.Services;

internal sealed class PersonnelTokenService(TokenService tokens)
{
    internal LoginResponse IssueForVerifiedStaff(
        Guid staffUserId,
        string role,
        TimeSpan sessionLength,
        string? departmentCode = null)
    {
        if (staffUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Staff user ID must not be empty.",
                nameof(staffUserId));
        }

        if (role is not (
            Roles.Supervisor or
            Roles.SeniorSupervisor or
            Roles.DepartmentOfficer))
        {
            throw new ArgumentException(
                "Invalid personnel role.", nameof(role));
        }

        var issuedToken = tokens.Issue(new TokenRequest(
            Subject: staffUserId.ToString(),
            Role: role,
            Lifetime: sessionLength,
            Department: departmentCode));

        return new LoginResponse(
            issuedToken.Token,
            issuedToken.ExpiresAt);
    }
}
