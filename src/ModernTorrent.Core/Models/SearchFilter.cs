namespace ModernTorrent.Core.Models;

public sealed record SearchFilter
{
    public string Query { get; init; } = string.Empty;
    public MediaKind? Kind { get; init; }
    public string Quality { get; init; } = "1080p";
    public long? MinSizeBytes { get; init; }
    public long? MaxSizeBytes { get; init; }
    public int MinSeeders { get; init; } = 1;
    public SortMode SortMode { get; init; } = SortMode.Popularity;
}
