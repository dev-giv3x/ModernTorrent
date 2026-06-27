namespace ModernTorrent.Core.Models;

public sealed record TorrentRelease
{
    public required string Id { get; init; }
    public required string MediaId { get; init; }
    public required string Title { get; init; }
    public required string MagnetUri { get; init; }
    public string Quality { get; init; } = "All";
    public string SourceName { get; init; } = "Legal provider";
    public long SizeBytes { get; init; }
    public int Seeders { get; init; }
    public int Peers { get; init; }
    public int Popularity { get; init; }
    public DateTimeOffset PublishedAt { get; init; } = DateTimeOffset.UtcNow;
}
