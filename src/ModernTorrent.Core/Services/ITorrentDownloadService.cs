using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface ITorrentDownloadService
{
    event EventHandler<DownloadItem>? DownloadUpdated;

    Task InitializeAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<DownloadItem>> GetDownloadsAsync(CancellationToken cancellationToken);
    Task<DownloadItem> EnqueueAsync(TorrentRelease release, string saveDirectory, CancellationToken cancellationToken);
    Task<DownloadItem> EnqueueMagnetAsync(string title, string magnetUri, string saveDirectory, CancellationToken cancellationToken);
    Task PauseAsync(Guid downloadId, CancellationToken cancellationToken);
    Task ResumeAsync(Guid downloadId, CancellationToken cancellationToken);
    Task RemoveAsync(Guid downloadId, bool deleteData, CancellationToken cancellationToken);
}
