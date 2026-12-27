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
        bool administrator = false)
    {
        // Select the development account and its role.
        var username = administrator
            ? "local-administrator"
            : "local-supervisor";

        var displayName = administrator
            ? "Local Administrator"
            : "Local Supervisor";

        var role = administrator
            ? PersonnelRoles.Administrator
            : PersonnelRoles.Supervisor;

        // Use a separate password for each account.
        var passwordVariable = administrator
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

        // Do not overwrite existing accounts or change their roles.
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