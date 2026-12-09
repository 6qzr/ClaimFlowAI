using System.Security.Cryptography;
using ClaimFlow.Modules.Documents.Storage;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Tests;

/// <summary>T3 task 1.2 (#16, built as T3 cover): private storage, type from content, checksum.</summary>
public sealed class DocumentStorageTests : IDisposable
{
    private static readonly byte[] Pdf = [.. "%PDF-1.7\n"u8, .. new byte[500]];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[100]];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. new byte[100]];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "claimflow-tests-" + Guid.NewGuid().ToString("N"));
    private readonly LocalDocumentStorage _storage;

    public DocumentStorageTests() =>
        _storage = new LocalDocumentStorage(Options.Create(new DocumentStorageOptions { StoragePath = _root }));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    public static TheoryData<byte[], string> Allowed => new()
    {
        { Pdf, "application/pdf" }, { Jpeg, "image/jpeg" }, { Png, "image/png" },
    };

    [Theory]
    [MemberData(nameof(Allowed))]
    public async Task Allowed_files_are_stored_with_their_detected_type_and_checksum(byte[] bytes, string type)
    {
        var result = await _storage.SaveAsync(new MemoryStream(bytes), maxBytes: 10_000);

        Assert.Null(result.ErrorCode);
        Assert.Equal(type, result.File!.ContentType);
        Assert.Equal(bytes.Length, result.File.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), result.File.Sha256);
        Assert.Matches("^[0-9a-f]{32}$", result.File.Key);

        await using var stored = _storage.Open(result.File.Key);
        var copy = new MemoryStream();
        await stored.CopyToAsync(copy);
        Assert.Equal(bytes, copy.ToArray());
    }

    [Fact]
    public async Task A_renamed_executable_is_refused_and_nothing_is_stored()
    {
        byte[] exe = [(byte)'M', (byte)'Z', 0x90, 0x00, .. new byte[100]];

        var result = await _storage.SaveAsync(new MemoryStream(exe), maxBytes: 10_000);

        Assert.Equal("unsupported_file_type", result.ErrorCode);
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    public async Task An_empty_file_is_refused()
    {
        var result = await _storage.SaveAsync(new MemoryStream(), maxBytes: 10_000);

        Assert.Equal("unsupported_file_type", result.ErrorCode);
    }

    [Fact]
    public async Task A_file_over_the_limit_is_refused_and_its_partial_copy_removed()
    {
        var result = await _storage.SaveAsync(new MemoryStream(Pdf), maxBytes: 100);

        Assert.Equal("file_too_large", result.ErrorCode);
        Assert.Empty(Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_file_exactly_at_the_limit_is_stored()
    {
        var result = await _storage.SaveAsync(new MemoryStream(Png), maxBytes: Png.Length);

        Assert.NotNull(result.File);
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("ABCDEF0123456789ABCDEF0123456789")]
    [InlineData("tooshort")]
    public void Anything_but_a_generated_key_is_refused(string key) =>
        Assert.Throws<ArgumentException>(() => _storage.Open(key));

    [Fact]
    public void Outside_development_the_api_does_not_start_without_a_storage_folder()
    {
        using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Production");
            host.UseSetting("Jwt:SigningKey", JwtOptions.NewKey()); // only the folder is missing here
        });

        var error = Assert.Throws<OptionsValidationException>(() => production.CreateClient());
        Assert.Contains("Documents:StoragePath", error.Message);
    }

    [Fact]
    public void The_api_uses_a_development_folder_when_none_is_configured()
    {
        using var factory = new WebApplicationFactory<Program>();

        Assert.IsType<LocalDocumentStorage>(factory.Services.GetRequiredService<IDocumentStorage>());
        Assert.False(string.IsNullOrWhiteSpace(
            factory.Services.GetRequiredService<IOptions<DocumentStorageOptions>>().Value.StoragePath));
    }
}
