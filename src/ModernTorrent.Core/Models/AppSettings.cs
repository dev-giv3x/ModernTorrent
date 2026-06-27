namespace ModernTorrent.Core.Models;

public sealed record AppSettings
{
    public string SaveDirectory { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads",
        "ModernTorrent");

    public string DefaultQuality { get; init; } = "1080p";
    public int MinSeeders { get; init; } = 1;
    public bool UnlimitedDownloadSpeed { get; init; } = true;
    public int MaxConcurrentDownloads { get; init; } = 3;
    public string Theme { get; init; } = "Dark";

    /// <summary>API-ключ TMDB (themoviedb.org). Нужен для постеров, описаний и метаданных.</summary>
    public string KinopoiskApiKey { get; set; } = string.Empty;
    /// <summary>Базовый URL Torznab/Jackett, например http://127.0.0.1:9117/api/v2.0/indexers/all/results/torznab/api</summary>
    public string TorznabBaseUrl { get; init; } = string.Empty;

    public string TorznabApiKey { get; init; } = string.Empty;

    public bool UseDemoCatalog { get; init; } = true;

    public bool IsSearchConfigured =>
        !string.IsNullOrWhiteSpace(TorznabBaseUrl) && !string.IsNullOrWhiteSpace(TorznabApiKey);
}
