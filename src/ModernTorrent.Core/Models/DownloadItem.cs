namespace ModernTorrent.Core.Models;

public sealed record DownloadItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string ReleaseId { get; init; } = string.Empty;
    public required string Title { get; init; }
    public required string MagnetUri { get; init; }
    public required string SaveDirectory { get; init; }
    public long SizeBytes { get; init; }
    public double Progress { get; init; }
    public long DownloadSpeedBytesPerSecond { get; init; }
    public int Seeders { get; init; }
    public int Peers { get; init; }
    public TimeSpan? Eta { get; init; }
    public DownloadStatus Status { get; init; } = DownloadStatus.Queued;
    public DateTimeOffset AddedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; init; }
    public string? LastError { get; init; }
}
