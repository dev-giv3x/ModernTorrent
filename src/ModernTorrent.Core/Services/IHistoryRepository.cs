using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface IHistoryRepository
{
    Task<IReadOnlyList<DownloadHistoryItem>> GetAsync(CancellationToken cancellationToken);
    Task AddAsync(DownloadHistoryItem item, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
}
