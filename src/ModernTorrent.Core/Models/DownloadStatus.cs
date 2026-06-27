namespace ModernTorrent.Core.Models;

public enum DownloadStatus
{
    Queued,
    Downloading,
    Paused,
    Completed,
    Error,
    Removed
}
