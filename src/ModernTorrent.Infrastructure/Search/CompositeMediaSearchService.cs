using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;

namespace ModernTorrent.Infrastructure.Search;

public sealed class CompositeMediaSearchService(
    TmdbTorznabMediaSearchService tmdbTorznabMediaSearchService,
    LegalDemoMediaSearchService demoMediaSearchService,
    ISettingsRepository settingsRepository) : IMediaSearchService
{
    public async Task<IReadOnlyList<MediaItem>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken)
    {
        var settings = await settingsRepository.GetAsync(cancellationToken);
        if (settings.UseDemoCatalog || !settings.IsSearchConfigured)
            return await demoMediaSearchService.SearchAsync(filter, cancellationToken);

        return await tmdbTorznabMediaSearchService.SearchAsync(filter, cancellationToken);
    }
}
