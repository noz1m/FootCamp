using Microsoft.Extensions.Logging;

namespace Infrastructure.Storage;

public class LocalFileStorage(string rootPath, ILogger<LocalFileStorage> logger) : IFileStorage
{
    private const string UrlPrefix = "/uploads/";

    // Имя файла генерируется сервером (GUID) — пользовательское имя в путь не попадает
    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct = default)
    {
        if (!StoragePath.IsSafeSegment(folder))
            throw new ArgumentException("Invalid storage folder.", nameof(folder));

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var directory = Path.Combine(rootPath, "uploads", folder);
        Directory.CreateDirectory(directory);

        await using (var stream = new FileStream(Path.Combine(directory, fileName), FileMode.CreateNew))
            await content.CopyToAsync(stream, ct);

        return $"{UrlPrefix}{folder}/{fileName}";
    }

    public Task DeleteAsync(string? url, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(UrlPrefix, StringComparison.Ordinal))
            return Task.CompletedTask;

        // ожидаем ровно /uploads/{folder}/{file} — без ".." и вложенных путей
        var parts = url[UrlPrefix.Length..].Split('/');
        if (parts.Length != 2 || !parts.All(StoragePath.IsSafeSegment))
            return Task.CompletedTask;

        var path = Path.Combine(rootPath, "uploads", parts[0], parts[1]);
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            // файл-сирота не должен ломать удаление записи
            logger.LogWarning(ex, "Failed to delete file {Path}", path);
        }

        return Task.CompletedTask;
    }
}
