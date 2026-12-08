using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace ClaimFlow.SharedKernel.Auth;

/// <summary>The <c>Jwt</c> settings. Compose fills <c>Jwt__SigningKey</c> from <c>JWT_SIGNING_KEY</c> in .env.</summary>
public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public const string Placeholder = "replace-me";

    /// <summary>HS256 signs with HMAC-SHA256, which needs a key of at least 256 bits.</summary>
    public const int MinimumKeyBytes = 32;

    /// <summary>A Base64-encoded random key of at least 32 bytes.</summary>
    public string? SigningKey { get; set; }

    public string Issuer { get; set; } = "claimflow-api";
    public string Audience { get; set; } = "claimflow";

    /// <summary>Why the key cannot be used, or null when it can.</summary>
    public static string? KeyProblem(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "Jwt:SigningKey is not set. Put JWT_SIGNING_KEY in .env (see src/api/README.md).";
        if (key == Placeholder)
            return "Jwt:SigningKey is still the placeholder 'replace-me'. Generate a key (see src/api/README.md).";

        var bytes = new byte[key.Length];
        if (!Convert.TryFromBase64String(key, bytes, out var length))
            return "Jwt:SigningKey must be Base64-encoded.";
        if (length < MinimumKeyBytes)
            return $"Jwt:SigningKey is {length} bytes; HS256 needs at least {MinimumKeyBytes}.";
        return null;
    }

    /// <summary>A fresh random key, used only when Development has none configured.</summary>
    public static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(MinimumKeyBytes));
}

/// <summary>Stops the API at startup when the signing key is missing, the placeholder or too short.</summary>
internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options) =>
        JwtOptions.KeyProblem(options.SigningKey) is { } problem
            ? ValidateOptionsResult.Fail(problem)
            : ValidateOptionsResult.Success;
}
