using Microsoft.AspNetCore.Http;

namespace Infrastructure.Helpers;

public enum UploadKind
{
    Image,       // фото стадиона, аватар, иконка игры
    ImageOrVideo // фото/видео к отзыву
}

// Проверка загружаемых файлов: белый список форматов, сигнатура содержимого и размер.
// Расширение из имени файла не доверяем — тип определяется по первым байтам.
// SVG и HTML запрещены: файлы раздаются с того же домена, скрипт внутри = XSS.
public static class UploadValidator
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const long MaxVideoBytes = 50 * 1024 * 1024;

    private record Format(string Extension, bool IsVideo, Func<byte[], bool> Matches);

    private static readonly Format[] Formats =
    [
        new(".png", false, b => StartsWith(b, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)),
        new(".jpg", false, b => StartsWith(b, 0xFF, 0xD8, 0xFF)),
        new(".gif", false, b => StartsWith(b, (byte)'G', (byte)'I', (byte)'F', (byte)'8')),
        new(".webp", false, b => StartsWith(b, (byte)'R', (byte)'I', (byte)'F', (byte)'F') &&
                                 b.Length >= 12 && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P'),
        // MP4: на смещении 4 — "ftyp"
        new(".mp4", true, b => b.Length >= 8 && b[4] == 'f' && b[5] == 't' && b[6] == 'y' && b[7] == 'p')
    ];

    private static bool StartsWith(byte[] data, params byte[] prefix) =>
        data.Length >= prefix.Length && data.AsSpan(0, prefix.Length).SequenceEqual(prefix);

    // Возвращает расширение, под которым файл нужно сохранить, или текст ошибки
    public static async Task<(string? Extension, string? Error)> ValidateAsync(IFormFile? file, UploadKind kind)
    {
        if (file == null || file.Length == 0)
            return (null, "File is empty.");

        var header = new byte[16];
        int read;
        await using (var stream = file.OpenReadStream())
            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);

        var format = Formats.FirstOrDefault(f => f.Matches(header[..read]));
        var allowedNames = kind == UploadKind.Image ? "png, jpg, gif or webp" : "png, jpg, gif, webp or mp4";

        if (format == null || (format.IsVideo && kind == UploadKind.Image))
            return (null, $"Unsupported file '{file.FileName}'. Allowed formats: {allowedNames}.");

        var limit = format.IsVideo ? MaxVideoBytes : MaxImageBytes;
        if (file.Length > limit)
            return (null, $"File '{file.FileName}' is too large. Maximum size is {limit / (1024 * 1024)} MB.");

        return (format.Extension, null);
    }
}
