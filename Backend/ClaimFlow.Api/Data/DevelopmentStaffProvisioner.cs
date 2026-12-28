using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public static class DevelopmentStaffProvisioner
{
    public static async Task CreateAsync(
        ClaimFlowContext db,
        IPasswordHasher<StaffCredential> hasher,
        bool administrator = false,
        string? departmentCode = null)
    {
        bool departmentOfficer = departmentCode != null;

        // Do not combine administrator and department roles.
        if (administrator && departmentOfficer)
        {
            throw new InvalidOperationException(
                "Select only one staff role.");
        }

        // Validate the selected department.
        if (departmentOfficer)
        {
            departmentCode = departmentCode!.Trim();

            bool activeDepartment = await db.Departments
                .AnyAsync(d =>
                    d.Code == departmentCode &&
                    d.IsActive);

            if (!activeDepartment)
            {
                throw new InvalidOperationException(
                    "An active department is required.");
            }
        }

        // Select the development account.
        var username = departmentOfficer
            ? $"local-department-{departmentCode}"
            : administrator
                ? "local-administrator"
                : "local-supervisor";

        var displayName = departmentOfficer
            ? $"Local Department Officer - {departmentCode}"
            : administrator
                ? "Local Administrator"
                : "Local Supervisor";

        var role = departmentOfficer
            ? PersonnelRoles.DepartmentOfficer
            : administrator
                ? PersonnelRoles.Administrator
                : PersonnelRoles.Supervisor;

        // Use a separate password for each role.
        var passwordVariable = departmentOfficer
            ? "CLAIMFLOW_DEMO_DEPARTMENT_PASSWORD"
            : administrator
                ? "CLAIMFLOW_DEMO_ADMIN_PASSWORD"
                : "CLAIMFLOW_DEMO_STAFF_PASSWORD";

        var password = Environment.GetEnvironmentVariable(
            passwordVariable);

        if (string.IsNullOrEmpty(password) ||
            password.Length < 12)
        {
            throw new InvalidOperationException(
                "A development password of at least 12 characters is required.");
        }

        // Do not overwrite existing accounts or change roles.
        if (await db.StaffUsers.AnyAsync(
            s => s.Username == username))
        {
            Console.WriteLine(
                $"Staff account '{username}' already exists.");

            return;
        }

        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = username,
            DisplayName = displayName,
            Role = role,
            DepartmentCode = departmentOfficer
                ? departmentCode
                : null,
            IsActive = true
        };

        var credential = new StaffCredential
        {
            StaffUserId = staff.Id,
            PasswordHash = string.Empty
        };

        credential.PasswordHash = hasher.HashPassword(
            credential, password);

        db.StaffUsers.Add(staff);
        db.StaffCredentials.Add(credential);

        await db.SaveChangesAsync();

        Console.WriteLine(
            $"Development staff account '{username}' created.");
    }
}