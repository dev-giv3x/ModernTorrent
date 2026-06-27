using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;

namespace ModernTorrent.Infrastructure.Search;

public sealed class LegalDemoMediaSearchService(ReleaseFilteringService filteringService) : IMediaSearchService
{
    private static readonly IReadOnlyList<MediaItem> Catalog =
    [
        new MediaItem
        {
            Id = "pd-night-1968",
            Title = "Night of the Living Dead",
            Kind = MediaKind.Movie,
            Year = 1968,
            Rating = 7.8,
            Genres = ["Horror", "Classic"],
            Description = "Public-domain catalog entry for validating search, release filtering and magnet downloads with user-provided legal sources.",
            PosterUrl = "https://upload.wikimedia.org/wikipedia/commons/3/35/Night_of_the_Living_Dead_%281968%29_theatrical_poster.jpg",
            Releases =
            [
                DemoRelease("pd-night-1968", "Night of the Living Dead WEB-DL 1080p", "1080p", 3_900_000_000, 120, 32, 95),
                DemoRelease("pd-night-1968", "Night of the Living Dead BluRay 720p", "720p", 2_100_000_000, 80, 20, 73),
                DemoRelease("pd-night-1968", "Night of the Living Dead CAMRip", "CAMRip", 900_000_000, 300, 110, 20)
            ]
        },
        new MediaItem
        {
            Id = "pd-sita-2008",
            Title = "Sita Sings the Blues",
            Kind = MediaKind.Movie,
            Year = 2008,
            Rating = 7.6,
            Genres = ["Animation", "Musical"],
            Description = "Creative Commons animated feature used here as a legal demo item. Replace provider adapters with licensed catalogs only.",
            PosterUrl = "https://upload.wikimedia.org/wikipedia/commons/f/fb/Sita_Sings_the_Blues_poster.jpg",
            Releases =
            [
                DemoRelease("pd-sita-2008", "Sita Sings the Blues WEB-DL 1080p", "1080p", 2_600_000_000, 64, 18, 82),
                DemoRelease("pd-sita-2008", "Sita Sings the Blues 2160p", "2160p", 8_500_000_000, 25, 8, 66)
            ]
        },
        new MediaItem
        {
            Id = "anime-demo-01",
            Title = "Open Anime Sample",
            Kind = MediaKind.Anime,
            Year = 2024,
            Rating = 8.2,
            Genres = ["Anime", "Sci-Fi"],
            Description = "Demo anime entry for UI and queue behavior. Use only magnet links for content you have rights to download.",
            PosterUrl = "https://picsum.photos/seed/open-anime-sample/420/630",
            Releases =
            [
                DemoRelease("anime-demo-01", "Open Anime Sample S01 WEBRip 1080p", "1080p", 12_000_000_000, 42, 14, 76),
                DemoRelease("anime-demo-01", "Open Anime Sample S01 TS 1080p", "TS 1080p", 7_000_000_000, 90, 25, 12)
            ]
        },
        new MediaItem
        {
            Id = "series-demo-01",
            Title = "Open Series Sample",
            Kind = MediaKind.Series,
            Year = 2023,
            Rating = 8.0,
            Genres = ["Documentary", "Technology"],
            Description = "Demo series entry showing season-sized releases, sorting by size and seeders, and resume after restart.",
            PosterUrl = "https://picsum.photos/seed/open-series-sample/420/630",
            Releases =
            [
                DemoRelease("series-demo-01", "Open Series Sample S01 WEB-DL 1080p", "1080p", 18_500_000_000, 58, 19, 88),
                DemoRelease("series-demo-01", "Open Series Sample S01 720p", "720p", 8_200_000_000, 52, 12, 60)
            ]
        }
    ];

    public Task<IReadOnlyList<MediaItem>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(filteringService.Apply(Catalog, filter));
    }

    private static TorrentRelease DemoRelease(
        string mediaId,
        string title,
        string quality,
        long sizeBytes,
        int seeders,
        int peers,
        int popularity)
    {
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(title)));
        return new TorrentRelease
        {
            Id = hash,
            MediaId = mediaId,
            Title = title,
            Quality = quality,
            SizeBytes = sizeBytes,
            Seeders = seeders,
            Peers = peers,
            Popularity = popularity,
            SourceName = "Legal demo",
            MagnetUri = $"magnet:?xt=urn:btih:{hash}&dn={Uri.EscapeDataString(title)}",
            PublishedAt = DateTimeOffset.UtcNow.AddDays(-popularity)
        };
    }
}
