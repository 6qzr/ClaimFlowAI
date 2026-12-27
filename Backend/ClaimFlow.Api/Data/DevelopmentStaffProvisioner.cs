using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public static class DevelopmentStaffProvisioner
{
    public static async Task CreateAsync(
        ClaimFlowContext db,
        IPasswordHasher<StaffCredential> hasher)
    {
        const string username = "local-supervisor";

        var password = Environment.GetEnvironmentVariable(
            "CLAIMFLOW_DEMO_STAFF_PASSWORD");

        if (string.IsNullOrEmpty(password) ||
            password.Length < 12)
        {
            throw new InvalidOperationException( "A development password of at least 12 characters is required.");
               
        }

        if (await db.StaffUsers.AnyAsync(
            s => s.Username == username))
        {
            Console.WriteLine("Staff account already exists.");
            return;
        }

        var staff = new StaffUser
        {
            Id = Guid.NewGuid(),
            Username = username,
            DisplayName = "Local Supervisor",
            Role = PersonnelRoles.Supervisor,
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

        Console.WriteLine("Development staff account created.");
    }
}