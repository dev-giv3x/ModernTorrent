namespace ModernTorrent.Core.Models;

public sealed record DownloadHistoryItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; init; }
    public required string MagnetUri { get; init; }
    public required string SavePath { get; init; }
    public long SizeBytes { get; init; }
    public DateTimeOffset CompletedAt { get; init; } = DateTimeOffset.UtcNow;
    public DownloadStatus Status { get; init; } = DownloadStatus.Completed;
}
