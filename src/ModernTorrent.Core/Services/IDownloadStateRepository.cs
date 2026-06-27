using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface IDownloadStateRepository
{
    Task<IReadOnlyList<DownloadItem>> GetAsync(CancellationToken cancellationToken);
    Task UpsertAsync(DownloadItem item, CancellationToken cancellationToken);
    Task RemoveAsync(Guid id, CancellationToken cancellationToken);
}
