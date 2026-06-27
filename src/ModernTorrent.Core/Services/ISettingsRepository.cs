using ModernTorrent.Core.Models;

namespace ModernTorrent.Core.Services;

public interface ISettingsRepository
{
    Task<AppSettings> GetAsync(CancellationToken cancellationToken);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}
