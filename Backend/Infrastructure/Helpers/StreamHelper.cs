using QRCoder;

namespace Infrastructure.Helpers;

public static class StreamHelper
{
    private static readonly string[] AllowedHosts =
    [
        "twitch.tv", "www.twitch.tv", "m.twitch.tv",
        "youtube.com", "www.youtube.com", "m.youtube.com", "youtu.be"
    ];

    // Разрешены только https-ссылки на Twitch и YouTube
    public static bool IsValidStreamUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        return uri.Scheme == Uri.UriSchemeHttps &&
               AllowedHosts.Contains(uri.Host.ToLowerInvariant()) &&
               uri.AbsolutePath.Length > 1; // не просто главная страница
    }

    public static string GetPlatform(string url) =>
        new Uri(url).Host.Contains("twitch", StringComparison.OrdinalIgnoreCase) ? "Twitch" : "YouTube";

    // PNG с QR-кодом ссылки — для зрителей в клубе
    public static byte[] GenerateQrPng(string text, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule);
    }
}
