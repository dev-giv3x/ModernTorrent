namespace ModernTorrent.Core.Models;

public sealed record FavoriteItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string MediaId { get; init; }
    public required string Title { get; init; }
    public string PosterUrl { get; init; } = string.Empty;
    public double Rating { get; init; }
    public int Year { get; init; }
    public MediaKind Kind { get; init; }
    public DateTimeOffset AddedAt { get; init; } = DateTimeOffset.UtcNow;
}
