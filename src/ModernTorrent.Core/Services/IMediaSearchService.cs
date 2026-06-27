using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface IMediaSearchService
{
    Task<IReadOnlyList<MediaItem>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken);
}
