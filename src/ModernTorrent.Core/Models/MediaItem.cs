namespace ModernTorrent.Core.Models;

public sealed record MediaItem
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? OriginalTitle { get; init; }
    public MediaKind Kind { get; init; }
    public int Year { get; init; }
    public double Rating { get; init; }
    public IReadOnlyList<string> Genres { get; init; } = Array.Empty<string>();
    public string Description { get; init; } = string.Empty;
    public string PosterUrl { get; init; } = string.Empty;
    public IReadOnlyList<TorrentRelease> Releases { get; init; } = Array.Empty<TorrentRelease>();

    public string GenresText => string.Join(", ", Genres);
}
