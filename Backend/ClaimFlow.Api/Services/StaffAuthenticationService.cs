using System.Security.Cryptography;
using System.Text;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

public class StaffAuthenticationService
{
    private readonly ClaimFlowContext _context;
    private readonly TimeProvider _clock;
    private readonly IPasswordHasher<StaffCredential> _passwordHasher;

    private static readonly TimeSpan SessionDuration =TimeSpan.FromMinutes(30);
        

    // Used to verify a dummy hash when no account exists.
    private static readonly StaffCredential DummyCredential = new()
    {
        StaffUserId = Guid.Empty,
        PasswordHash = string.Empty
    };

    private static readonly string DummyPasswordHash =
        new PasswordHasher<StaffCredential>().HashPassword(
            DummyCredential,
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    public StaffAuthenticationService(
        ClaimFlowContext context,
        TimeProvider clock,
        IPasswordHasher<StaffCredential> passwordHasher)
    {
        _context = context;
        _clock = clock;
        _passwordHasher = passwordHasher;
    }

    // Authenticate the staff member and create a session.
    public async Task<PersonnelLoginResponse?> LoginAsync(
        PersonnelLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrEmpty(request.Password) ||
            request.Username.Length > 256 ||
            request.Password.Length > 1024)
        {
            return null;
        }

        var staff = await _context.StaffUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(s =>
                s.Username == request.Username);

        var credential = staff == null
            ? null
            : await _context.StaffCredentials
                .SingleOrDefaultAsync(c =>
                    c.StaffUserId == staff.Id);

        var verification = _passwordHasher.VerifyHashedPassword(
            credential ?? DummyCredential,
            credential?.PasswordHash ?? DummyPasswordHash,
            request.Password);

        if (staff == null ||
            !staff.IsActive ||
            credential == null ||
            verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verification ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            credential.PasswordHash =
                _passwordHasher.HashPassword(
                    credential,
                    request.Password);
        }

        var token = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var now = _clock.GetUtcNow();

        var session = new StaffSession
        {
            TokenHash = HashToken(token),
            StaffUserId = staff.Id,
            CreatedAt = now,
            ExpiresAt = now.Add(SessionDuration)
        };

        _context.StaffSessions.Add(session);

        await _context.SaveChangesAsync();

        return new PersonnelLoginResponse
        {
            Token = token,
            StaffId = staff.Id,
            DisplayName = staff.DisplayName,
            Role = staff.Role,
            DepartmentCode = staff.DepartmentCode,
            ExpiresAt = session.ExpiresAt
        };
    }

    // Return the current staff member from a valid token.
    public async Task<StaffUser?> GetStaffAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            token.Length != 64)
        {
            return null;
        }

        var tokenHash = HashToken(token);

        var session = await _context.StaffSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(s =>
                s.TokenHash == tokenHash);

        if (session == null ||
            session.ExpiresAt <= _clock.GetUtcNow())
        {
            return null;
        }

        return await _context.StaffUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(s =>
                s.Id == session.StaffUserId &&
                s.IsActive);
    }

    // Store a hash instead of the original session token.
    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)));
    }
}