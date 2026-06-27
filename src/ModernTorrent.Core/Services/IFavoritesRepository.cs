using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface IFavoritesRepository
{
    Task<IReadOnlyList<FavoriteItem>> GetAsync(CancellationToken cancellationToken);
    Task AddOrUpdateAsync(FavoriteItem item, CancellationToken cancellationToken);
    Task RemoveAsync(string mediaId, CancellationToken cancellationToken);
}
