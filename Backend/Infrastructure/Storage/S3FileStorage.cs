using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Storage;

// Настройки S3 (AWS S3 или совместимые: MinIO, Cloudflare R2, Yandex Object Storage, DigitalOcean Spaces)
public class S3StorageOptions
{
    public string Bucket { get; set; } = null!;
    public string? Region { get; set; }          // для AWS, например eu-central-1
    public string? ServiceUrl { get; set; }      // для S3-совместимых хранилищ, например http://localhost:9000
    public string? AccessKey { get; set; }       // секрет — в user-secrets / переменных окружения
    public string? SecretKey { get; set; }
    public string PublicBaseUrl { get; set; } = null!; // откуда файлы раздаются клиентам (бакет или CDN)
    public bool ForcePathStyle { get; set; }     // true для MinIO и большинства совместимых хранилищ
}

public class S3FileStorage(IAmazonS3 s3, S3StorageOptions options, ILogger<S3FileStorage> logger) : IFileStorage
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".mp4"] = "video/mp4"
    };

    private string BaseUrl => options.PublicBaseUrl.TrimEnd('/') + "/";

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct = default)
    {
        if (!StoragePath.IsSafeSegment(folder))
            throw new ArgumentException("Invalid storage folder.", nameof(folder));

        var key = $"{folder}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";

        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Bucket,
            Key = key,
            InputStream = content,
            // тип задаём сами по проверенной сигнатуре — не по имени файла от клиента
            ContentType = ContentTypes.GetValueOrDefault(extension, "application/octet-stream"),
            AutoCloseStream = false
        }, ct);

        return BaseUrl + key;
    }

    public async Task DeleteAsync(string? url, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(BaseUrl, StringComparison.Ordinal))
            return;

        var parts = url[BaseUrl.Length..].Split('/');
        if (parts.Length != 2 || !parts.All(StoragePath.IsSafeSegment))
            return;

        try
        {
            await s3.DeleteObjectAsync(options.Bucket, $"{parts[0]}/{parts[1]}", ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete S3 object {Url}", url);
        }
    }
}

internal static class StoragePath
{
    public static bool IsSafeSegment(string segment) =>
        !string.IsNullOrEmpty(segment) &&
        segment != "." && segment != ".." &&
        segment.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.');
}
