using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure.Search.Kinopoisk;
using ModernTorrent.Infrastructure.Search.Torznab;

namespace ModernTorrent.Infrastructure.Search;

public sealed class TmdbTorznabMediaSearchService(
    KinopoiskClient kinopoiskClient,
    TorznabClient torznabClient,
    ReleaseFilteringService filteringService,
    ISettingsRepository settingsRepository) : IMediaSearchService
{
    // Кэш, чтобы не грузить топ заново при каждом переключении кнопок
    private readonly Dictionary<string, IReadOnlyList<MediaItem>> _catalogCache = new();
    public async Task<IReadOnlyList<MediaItem>> SearchAsync(SearchFilter filter, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = await settingsRepository.GetAsync(cancellationToken);

        if (!settings.IsSearchConfigured)
            return [];

        // ЕСЛИ ЭТО КАТАЛОГ (ПУСТОЙ ПОИСК)
        if (string.IsNullOrWhiteSpace(filter.Query))
        {
            var catalogItems = await BuildCatalogAsync(filter, settings, cancellationToken);
            System.Console.WriteLine($"[DEBUG] Каталог загружен: {catalogItems.Count} элементов. Скипаем фильтры.");
            return catalogItems; // <--- ВОТ ТУТ МЫ СРАЗУ ОТДАЕМ КАТАЛОГ
        }

        // ЕСЛИ ЭТО ТЕКСТОВЫЙ ПОИСК
        if (string.IsNullOrWhiteSpace(settings.KinopoiskApiKey))
        {
            // Для чистого торзнаба фильтр обязателен
            var torznabItems = await BuildFromTorznabOnlyAsync(filter, settings, cancellationToken);
            return filteringService.Apply(torznabItems, filter);
        }

// ДЛЯ КИНОПОИСКА — возвращаем напрямую! Он сам всё отфильтровал внутри API
        var kpItems = await BuildFromKinopoiskAsync(filter, settings, cancellationToken);
        System.Console.WriteLine($"[DEBUG] Кинопоиск вернул напрямую без удушения фильтрами: {kpItems.Count} элементов.");
        return kpItems;
    }

    private async Task<List<MediaItem>> BuildFromKinopoiskAsync(
    SearchFilter filter,
    AppSettings settings,
    CancellationToken cancellationToken)
{
    var candidates = await kinopoiskClient.SearchAsync(filter.Query, filter.Kind, settings.KinopoiskApiKey, cancellationToken);
    var mediaItems = new List<MediaItem>();

    // Ограничиваем топ-5, чтобы не душить сеть
    var limitedCandidates = candidates.Take(5).ToList();
    
    // Пускаем в 2 потока
    using var semaphore = new SemaphoreSlim(2);

    var tasks = limitedCandidates.Select(async candidate =>
    {
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            System.Console.WriteLine($"[DEBUG] Kinopoisk found film: '{candidate.Title}'. Found torrent...");

            // Даем Джеккету максимум 10 секунд. Если не успел — идет лесом
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(30));

            var torznabReleases = await torznabClient.SearchAsync(
                candidate.SearchQuery,
                candidate.Kind,
                settings.TorznabBaseUrl,
                settings.TorznabApiKey,
                cts.Token);

            System.Console.WriteLine($"[DEBUG] Torznab return razdach for '{candidate.Title}': {torznabReleases.Count}");

            if (torznabReleases.Count > 0)
            {
                var item = MapMediaItem(candidate, torznabReleases);
                // Лочим список, чтобы потоки не передрались при добавлении
                lock (mediaItems)
                {
                    mediaItems.Add(item);
                }
            }
        }
        catch (OperationCanceledException)
        {
            System.Console.WriteLine($"[WARN] Скипнули '{candidate.Title}': Jackett словил таймаут 30 сек.");
        }
        catch (System.Exception ex)
        {
            System.Console.WriteLine($"[ERROR] Скипнули '{candidate.Title}': {ex.Message}");
        }
        finally
        {
            semaphore.Release();
        }
    });

    // Ждем, пока все отработают
    await Task.WhenAll(tasks);

    return mediaItems;
}

    private async Task<List<MediaItem>> BuildCatalogAsync(
        SearchFilter filter,
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        var cacheKey = filter.Kind?.ToString() ?? "All";
        System.Console.WriteLine($"[DEBUG] Собираем базу для каталога. Категория: {cacheKey}");

        if (string.IsNullOrWhiteSpace(settings.KinopoiskApiKey))
            return [];

        // 1. Проверяем кэш. Если уже скачали этот топ — отдаем моментально
        if (_catalogCache.TryGetValue(cacheKey, out var cachedItems))
        {
            System.Console.WriteLine("[DEBUG] Отдали каталог из кэша!");
            return cachedItems.ToList();
        }

        try
        {
            // 2. Идем в наш новый метод за ТОПом
            var candidates = await kinopoiskClient.GetPopularCatalogAsync(filter.Kind, settings.KinopoiskApiKey, cancellationToken);
        
            var mediaItems = new List<MediaItem>();
            foreach (var candidate in candidates)
            {
                // Торренты не ищем, только формируем красивые карточки с постерами
                mediaItems.Add(MapMediaItem(candidate, new List<TorznabRelease>()));
            }

            // 3. Сохраняем в кэш
            _catalogCache[cacheKey] = mediaItems;

            return mediaItems;
        }
        catch (System.Exception ex)
        {
            System.Console.WriteLine($"[ERROR] Ошибка сборки каталога: {ex.Message}");
            return [];
        }
    }

    private async Task<List<MediaItem>> BuildFromTorznabOnlyAsync(
        SearchFilter filter,
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        var torznabReleases = await torznabClient.SearchAsync(
            filter.Query,
            filter.Kind,
            settings.TorznabBaseUrl,
            settings.TorznabApiKey,
            cancellationToken);

        return torznabReleases
            .GroupBy(release => NormalizeGroupKey(release.Title))
            .Select(group =>
            {
                var sample = group.First();
                var mediaId = $"torznab-{Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(group.Key)))[..12].ToLowerInvariant()}";
                return new MediaItem
                {
                    Id = mediaId,
                    Title = group.Key,
                    Kind = filter.Kind ?? InferKind(sample.Title),
                    Year = ExtractYear(sample.Title),
                    Rating = 0,
                    Description = "Результаты Torznab. Добавьте API-ключ Кинопоиска в настройках.",
                    Releases = group.Select(release => MapRelease(mediaId, release)).ToList()
                };
            })
            .ToList();
    }

    private static MediaItem MapMediaItem(KinopoiskMediaCandidate candidate, IReadOnlyList<TorznabRelease> torznabReleases) =>
        new()
        {
            Id = candidate.Id,
            Title = candidate.Title,
            OriginalTitle = candidate.OriginalTitle,
            Kind = candidate.Kind,
            Year = candidate.Year,
            Rating = candidate.Rating,
            Genres = candidate.Genres,
            Description = candidate.Description,
            PosterUrl = candidate.PosterUrl,
            Releases = torznabReleases.Select(release => MapRelease(candidate.Id, release)).ToList()
        };

    private static TorrentRelease MapRelease(string mediaId, TorznabRelease release) =>
        new()
        {
            Id = release.Id,
            MediaId = mediaId,
            Title = release.Title,
            MagnetUri = release.MagnetUri,
            Quality = release.Quality,
            SourceName = release.SourceName,
            SizeBytes = release.SizeBytes,
            Seeders = release.Seeders,
            Peers = release.Peers,
            Popularity = release.Popularity,
            PublishedAt = release.PublishedAt
        };

    private static MediaKind InferKind(string title)
    {
        var normalized = title.ToLowerInvariant();
        if (normalized.Contains("season", StringComparison.Ordinal) || normalized.Contains("s0", StringComparison.Ordinal))
            return MediaKind.Series;

        if (normalized.Contains("anime", StringComparison.Ordinal))
            return MediaKind.Anime;

        return MediaKind.Movie;
    }

    private static string NormalizeGroupKey(string title)
    {
        var normalized = title;
        foreach (var token in new[] { "1080p", "720p", "2160p", "4K", "WEB-DL", "BluRay", "x264", "x265", "HEVC", "HDR" })
            normalized = normalized.Replace(token, string.Empty, StringComparison.OrdinalIgnoreCase);

        return normalized.Trim(' ', '.', '-', '_');
    }

    private static int ExtractYear(string title)
    {
        var match = System.Text.RegularExpressions.Regex.Match(title, @"\b(19|20)\d{2}\b");
        return match.Success && int.TryParse(match.Value, out var year) ? year : 0;
    }
}