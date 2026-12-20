using System.Security.Cryptography;
using ClaimFlow.Api.Services;

namespace ClaimFlow.Api.Tests;

// Each test gets its own temporary folder, deleted afterwards, so tests never touch real uploads.
public class DocumentStorageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly LocalDocumentStorage _storage;

    public DocumentStorageTests() => _storage = new LocalDocumentStorage(_folder);

    // xUnit creates a new instance per test and calls Dispose after it.
    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static readonly byte[] Pdf = [.. "%PDF-1.7 synthetic test file"u8];

    private bool NothingStored() => !Directory.Exists(_folder) || !Directory.EnumerateFiles(_folder).Any();

    private static byte[] PdfOfSize(long size)
    {
        var bytes = new byte[size];
        Pdf.CopyTo(bytes, 0);
        return bytes;
    }

    [Fact]
    public async Task SavesPdfUnderGeneratedKeyWithChecksum()
    {
        var result = await _storage.SaveAsync(new MemoryStream(Pdf));

        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.File);
        Assert.Equal("application/pdf", result.File.ContentType);
        Assert.Equal(Pdf.Length, result.File.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Pdf)), result.File.Sha256);
        Assert.Matches("^[0-9a-f]{32}$", result.File.Key);
        Assert.True(File.Exists(Path.Combine(_folder, result.File.Key)));
    }

    [Fact]
    public async Task RejectsRenamedExecutable()
    {
        // Windows executables start with "MZ", whatever the file is called.
        byte[] executable = [.. "MZ synthetic executable"u8];

        var result = await _storage.SaveAsync(new MemoryStream(executable));

        Assert.Equal("unsupported_file_type", result.ErrorCode);
        Assert.Null(result.File);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task RejectsFileOverTenMegabytes()
    {
        var result = await _storage.SaveAsync(new MemoryStream(PdfOfSize(LocalDocumentStorage.MaxBytes + 1)));

        Assert.Equal("file_too_large", result.ErrorCode);
        Assert.Null(result.File);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task AcceptsFileOfExactlyTenMegabytes()
    {
        var result = await _storage.SaveAsync(new MemoryStream(PdfOfSize(LocalDocumentStorage.MaxBytes)));

        Assert.Null(result.ErrorCode);
        Assert.Equal(LocalDocumentStorage.MaxBytes, result.File!.SizeBytes);
    }

    [Theory]
    [InlineData("FFD8FFE0", "image/jpeg")]
    [InlineData("89504E470D0A1A0A", "image/png")]
    public async Task DetectsJpegAndPng(string signatureHex, string expectedType)
    {
        byte[] bytes = [.. Convert.FromHexString(signatureHex), 1, 2, 3];

        var result = await _storage.SaveAsync(new MemoryStream(bytes));

        Assert.Equal(expectedType, result.File!.ContentType);
    }

    [Fact]
    public async Task RejectsEmptyFile()
    {
        var result = await _storage.SaveAsync(new MemoryStream());

        Assert.Equal("unsupported_file_type", result.ErrorCode);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task OpenReturnsSavedBytes()
    {
        var saved = await _storage.SaveAsync(new MemoryStream(Pdf));

        using var stream = _storage.Open(saved.File!.Key);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(Pdf, copy.ToArray());
    }

    [Theory]
    [InlineData(@"..\appsettings.json")]
    [InlineData("../appsettings.json")]
    [InlineData("")]
    public void OpenRefusesAnythingButAKey(string key)
    {
        Assert.Throws<ArgumentException>(() => _storage.Open(key));
    }

    [Fact]
    public void OpenUnknownKeyThrowsFileNotFound()
    {
        Assert.Throws<FileNotFoundException>(() => _storage.Open(Guid.NewGuid().ToString("N")));
    }
}
