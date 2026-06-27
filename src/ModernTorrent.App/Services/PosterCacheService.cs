using System.Security.Cryptography;
using System.Text;
using Avalonia.Media.Imaging;
using ModernTorrent.Infrastructure;

namespace ModernTorrent.App.Services;

public sealed class PosterCacheService
{
    private readonly HttpClient _httpClient = new();

    public async Task<Bitmap?> LoadAsync(string posterUrl, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(posterUrl))
            return null;

        try
        {
            AppDataPaths.Ensure();
            var extension = Path.GetExtension(new Uri(posterUrl).AbsolutePath);
            if (string.IsNullOrWhiteSpace(extension) || extension.Length > 8)
                extension = ".img";

            var cachePath = Path.Combine(AppDataPaths.PosterCacheDirectory, Hash(posterUrl) + extension);
            if (!File.Exists(cachePath))
            {
                await using var remote = await _httpClient.GetStreamAsync(posterUrl, cancellationToken);
                await using var local = File.Create(cachePath);
                await remote.CopyToAsync(local, cancellationToken);
            }

            await using var stream = File.OpenRead(cachePath);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }
}
