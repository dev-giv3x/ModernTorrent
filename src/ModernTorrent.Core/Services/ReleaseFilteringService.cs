using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public sealed class ReleaseFilteringService
{
    private static readonly string[] LowQualityMarkers =
    [
        "cam",
        "camrip",
        "ts",
        "telesync",
        "tc",
        "telecine",
        "screener",
        "scr",
        "dvdscr",
        "hdcam",
        "hqcam",
        "xbet"
    ];

    public IReadOnlyList<MediaItem> Apply(IEnumerable<MediaItem> mediaItems, SearchFilter filter)
    {
        var normalizedQuery = Normalize(filter.Query);
        var normalizedQuality = Normalize(filter.Quality);

        var filtered = mediaItems
            .Where(item => MatchesKind(item, filter.Kind))
            .Where(item => MatchesQuery(item, normalizedQuery))
            .Select(item => item with { Releases = FilterReleases(item.Releases, filter, normalizedQuality) })
            .Where(item => item.Releases.Count > 0);

        return filter.SortMode switch
        {
            SortMode.Rating => filtered.OrderByDescending(item => item.Rating).ToList(),
            SortMode.Size => filtered.OrderByDescending(item => item.Releases.Max(release => release.SizeBytes)).ToList(),
            SortMode.Seeders => filtered.OrderByDescending(item => item.Releases.Max(release => release.Seeders)).ToList(),
            _ => filtered.OrderByDescending(item => item.Releases.Max(release => release.Popularity)).ToList()
        };
    }

    public bool IsAllowedRelease(TorrentRelease release, SearchFilter filter)
    {
        var quality = Normalize(filter.Quality);
        return !IsLowQuality(release)
            && MatchesQuality(release, quality)
            && release.Seeders >= filter.MinSeeders
            && (!filter.MinSizeBytes.HasValue || release.SizeBytes >= filter.MinSizeBytes.Value)
            && (!filter.MaxSizeBytes.HasValue || release.SizeBytes <= filter.MaxSizeBytes.Value);
    }

    private IReadOnlyList<TorrentRelease> FilterReleases(
        IEnumerable<TorrentRelease> releases,
        SearchFilter filter,
        string normalizedQuality)
    {
        var filtered = releases
            .Where(release => !IsLowQuality(release))
            .Where(release => MatchesQuality(release, normalizedQuality))
            .Where(release => release.Seeders >= filter.MinSeeders)
            .Where(release => !filter.MinSizeBytes.HasValue || release.SizeBytes >= filter.MinSizeBytes.Value)
            .Where(release => !filter.MaxSizeBytes.HasValue || release.SizeBytes <= filter.MaxSizeBytes.Value);

        return filter.SortMode switch
        {
            SortMode.Size => filtered.OrderByDescending(release => release.SizeBytes).ToList(),
            SortMode.Seeders => filtered.OrderByDescending(release => release.Seeders).ToList(),
            _ => filtered.OrderByDescending(release => release.Popularity).ThenByDescending(release => release.Seeders).ToList()
        };
    }

    private static bool MatchesKind(MediaItem item, MediaKind? kind) =>
        !kind.HasValue || item.Kind == kind.Value;

    private static bool MatchesQuery(MediaItem item, string normalizedQuery)
    {
        if (string.IsNullOrWhiteSpace(normalizedQuery))
            return true;

        return Normalize(item.Title).Contains(normalizedQuery, StringComparison.Ordinal)
            || Normalize(item.OriginalTitle ?? string.Empty).Contains(normalizedQuery, StringComparison.Ordinal)
            || item.Genres.Any(genre => Normalize(genre).Contains(normalizedQuery, StringComparison.Ordinal));
    }

    private static bool IsLowQuality(TorrentRelease release)
    {
        var text = Normalize(release.Title + " " + release.Quality);
        return LowQualityMarkers.Any(marker => text.Contains(marker, StringComparison.Ordinal));
    }

    private static bool MatchesQuality(TorrentRelease release, string normalizedQuality)
    {
        if (string.IsNullOrWhiteSpace(normalizedQuality) || normalizedQuality is "all" or "любое")
            return true;

        var text = Normalize(release.Title + " " + release.Quality);
        return text.Contains(normalizedQuality, StringComparison.Ordinal);
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();
}
