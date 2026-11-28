using System.Text;
using Infrastructure.Helpers;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests.Helpers;

public class UploadValidatorTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10];
    private static readonly byte[] Gif = "GIF89a"u8.ToArray();
    private static readonly byte[] Webp = [.. "RIFF"u8.ToArray(), 0, 0, 0, 0, .. "WEBPVP8 "u8.ToArray()];
    private static readonly byte[] Mp4 = [0, 0, 0, 0x18, .. "ftypmp42"u8.ToArray()];

    private static IFormFile File(byte[] header, string name, long? size = null)
    {
        var content = header.Concat(new byte[64]).ToArray();
        return new FormFile(new MemoryStream(content), 0, size ?? content.Length, "file", name);
    }

    [Theory]
    [InlineData("png", ".png")]
    [InlineData("jpg", ".jpg")]
    [InlineData("gif", ".gif")]
    [InlineData("webp", ".webp")]
    public async Task Image_DetectedByContent(string kind, string expected)
    {
        var header = kind switch { "png" => Png, "jpg" => Jpg, "gif" => Gif, _ => Webp };

        var (extension, error) = await UploadValidator.ValidateAsync(File(header, "photo.bin"), UploadKind.Image);

        Assert.Null(error);
        Assert.Equal(expected, extension);
    }

    [Fact]
    public async Task ExtensionIsTakenFromContent_NotFromFileName()
    {
        // PNG, названный .html — сохранится как .png
        var (extension, error) = await UploadValidator.ValidateAsync(File(Png, "evil.html"), UploadKind.Image);

        Assert.Null(error);
        Assert.Equal(".png", extension);
    }

    [Theory]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>", "icon.svg")]
    [InlineData("<html><script>alert(1)</script></html>", "photo.jpg")] // HTML, переименованный в .jpg
    [InlineData("MZ executable", "photo.png")]
    public async Task ScriptsAndUnknownContent_AreRejected(string content, string name)
    {
        var (extension, error) = await UploadValidator.ValidateAsync(File(Encoding.UTF8.GetBytes(content), name), UploadKind.Image);

        Assert.Null(extension);
        Assert.Contains("Unsupported", error);
    }

    [Fact]
    public async Task Video_AllowedOnlyWhereVideoIsExpected()
    {
        Assert.NotNull((await UploadValidator.ValidateAsync(File(Mp4, "clip.mp4"), UploadKind.Image)).Error);

        var (extension, error) = await UploadValidator.ValidateAsync(File(Mp4, "clip.mp4"), UploadKind.ImageOrVideo);
        Assert.Null(error);
        Assert.Equal(".mp4", extension);
    }

    [Fact]
    public async Task ImageOver5Mb_IsRejected()
    {
        var (_, error) = await UploadValidator.ValidateAsync(File(Png, "big.png", size: UploadValidator.MaxImageBytes + 1), UploadKind.Image);

        Assert.Contains("too large", error);
    }

    [Fact]
    public async Task VideoUpTo50Mb_IsAllowed()
    {
        var (_, error) = await UploadValidator.ValidateAsync(File(Mp4, "clip.mp4", size: 40L * 1024 * 1024), UploadKind.ImageOrVideo);

        Assert.Null(error);
    }

    [Fact]
    public async Task EmptyOrMissingFile_IsRejected()
    {
        Assert.Equal("File is empty.", (await UploadValidator.ValidateAsync(null, UploadKind.Image)).Error);
        Assert.Equal("File is empty.", (await UploadValidator.ValidateAsync(File([], "x.png", size: 0), UploadKind.Image)).Error);
    }
}

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "footcamp-storage-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage storage;

    public LocalFileStorageTests()
    {
        storage = new LocalFileStorage(root, NullLogger<LocalFileStorage>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private string PathOf(string url) => Path.Combine(root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public async Task Save_WritesFileAndReturnsPublicUrl()
    {
        var url = await storage.SaveAsync(new MemoryStream([1, 2, 3]), "stadiums", ".PNG");

        Assert.Matches(@"^/uploads/stadiums/[0-9a-f]{32}\.png$", url);
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(PathOf(url)));
    }

    [Fact]
    public async Task Delete_RemovesFile()
    {
        var url = await storage.SaveAsync(new MemoryStream([1]), "avatars", ".jpg");

        await storage.DeleteAsync(url);

        Assert.False(File.Exists(PathOf(url)));
    }

    [Theory]
    [InlineData("../secrets")]
    [InlineData("a/b")]
    [InlineData("..")]
    [InlineData("")]
    public async Task Save_RejectsUnsafeFolder(string folder)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(new MemoryStream([1]), folder, ".png"));
    }

    [Theory]
    [InlineData("/uploads/../appsettings.json")]
    [InlineData("/uploads/stadiums/../../appsettings.json")]
    [InlineData("/etc/passwd")]
    [InlineData("https://cdn.example.com/x.png")]
    [InlineData(null)]
    public async Task Delete_IgnoresUrlsOutsideUploads(string? url)
    {
        // файл рядом с uploads не должен быть удалён
        Directory.CreateDirectory(root);
        var victim = Path.Combine(root, "appsettings.json");
        await File.WriteAllTextAsync(victim, "{}");

        await storage.DeleteAsync(url);

        Assert.True(File.Exists(victim));
    }
}
