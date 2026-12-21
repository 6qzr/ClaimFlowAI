using System.Security.Cryptography;
using ClaimFlow.Api.Services;

namespace ClaimFlow.Api.Tests;

// Each test gets its own temporary folder, deleted afterwards, so tests never touch real uploads.
public class DocumentStorageTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly LocalDocumentStorage storage;

    public DocumentStorageTests() => storage = new LocalDocumentStorage(folder);

    // xUnit creates a new instance per test and calls Dispose after it.
    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static readonly byte[] Pdf = [.. "%PDF-1.7 synthetic test file"u8];

    private bool NothingStored() => !Directory.Exists(folder) || !Directory.EnumerateFiles(folder).Any();

    private static byte[] PdfOfSize(long size)
    {
        var bytes = new byte[size];
        Pdf.CopyTo(bytes, 0);
        return bytes;
    }

    [Fact]
    public async Task Pdf_is_saved_under_a_generated_key_with_its_checksum()
    {
        var result = await storage.SaveAsync(new MemoryStream(Pdf));

        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.File);
        Assert.Equal("application/pdf", result.File.ContentType);
        Assert.Equal(Pdf.Length, result.File.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Pdf)), result.File.Sha256);
        Assert.Matches("^[0-9a-f]{32}$", result.File.Key);
        Assert.True(File.Exists(Path.Combine(folder, result.File.Key)));
    }

    [Fact]
    public async Task Renamed_executable_is_refused()
    {
        // Windows executables start with "MZ", whatever the file is called.
        byte[] executable = [.. "MZ synthetic executable"u8];

        var result = await storage.SaveAsync(new MemoryStream(executable));

        Assert.Equal("unsupported_file_type", result.ErrorCode);
        Assert.Null(result.File);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task File_over_ten_megabytes_is_refused()
    {
        var result = await storage.SaveAsync(new MemoryStream(PdfOfSize(LocalDocumentStorage.MaxBytes + 1)));

        Assert.Equal("file_too_large", result.ErrorCode);
        Assert.Null(result.File);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task File_of_exactly_ten_megabytes_is_accepted()
    {
        var result = await storage.SaveAsync(new MemoryStream(PdfOfSize(LocalDocumentStorage.MaxBytes)));

        Assert.Null(result.ErrorCode);
        Assert.Equal(LocalDocumentStorage.MaxBytes, result.File!.SizeBytes);
    }

    [Theory]
    [InlineData("FFD8FFE0", "image/jpeg")]
    [InlineData("89504E470D0A1A0A", "image/png")]
    public async Task Jpeg_and_png_are_detected(string signatureHex, string expectedType)
    {
        byte[] bytes = [.. Convert.FromHexString(signatureHex), 1, 2, 3];

        var result = await storage.SaveAsync(new MemoryStream(bytes));

        Assert.Equal(expectedType, result.File!.ContentType);
    }

    [Fact]
    public async Task Empty_file_is_refused()
    {
        var result = await storage.SaveAsync(new MemoryStream());

        Assert.Equal("unsupported_file_type", result.ErrorCode);
        Assert.True(NothingStored());
    }

    [Fact]
    public async Task Open_returns_the_saved_bytes()
    {
        var saved = await storage.SaveAsync(new MemoryStream(Pdf));

        using var stream = storage.Open(saved.File!.Key);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);

        Assert.Equal(Pdf, copy.ToArray());
    }

    [Theory]
    [InlineData(@"..\appsettings.json")]
    [InlineData("../appsettings.json")]
    [InlineData("")]
    public void Open_refuses_anything_but_a_key(string key)
    {
        Assert.Throws<ArgumentException>(() => storage.Open(key));
    }

    [Fact]
    public void Open_unknown_key_throws_file_not_found()
    {
        Assert.Throws<FileNotFoundException>(() => storage.Open(Guid.NewGuid().ToString("N")));
    }

    [Fact]
    public async Task Delete_removes_the_stored_file()
    {
        var saved = await storage.SaveAsync(new MemoryStream(Pdf));

        storage.Delete(saved.File!.Key);

        Assert.True(NothingStored());
    }
}
