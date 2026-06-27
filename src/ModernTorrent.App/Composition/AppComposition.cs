using ModernTorrent.App.Services;
using ModernTorrent.App.ViewModels;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure;
using ModernTorrent.Infrastructure.Persistence;
using ModernTorrent.Infrastructure.Repositories;
using ModernTorrent.Infrastructure.Search;
using ModernTorrent.Infrastructure.Search.Kinopoisk;
using ModernTorrent.Infrastructure.Search.Torznab;
using ModernTorrent.Infrastructure.Torrent;

namespace ModernTorrent.App.Composition;

public sealed class AppComposition : IDisposable
{
    private readonly ITorrentDownloadService _torrentDownloadService;

    private AppComposition(
        MainWindowViewModel mainWindowViewModel,
        FolderPickerService folderPickerService,
        ITorrentDownloadService torrentDownloadService)
    {
        MainWindowViewModel = mainWindowViewModel;
        FolderPickerService = folderPickerService;
        _torrentDownloadService = torrentDownloadService;
    }

    public MainWindowViewModel MainWindowViewModel { get; }
    public FolderPickerService FolderPickerService { get; }

    public static AppComposition Build()
    {
        var connectionFactory = new SqliteConnectionFactory();
        var initializer = new SqliteDatabaseInitializer(connectionFactory);
        initializer.Initialize();

        ISettingsRepository settingsRepository = new SettingsRepository(connectionFactory);
        IDownloadStateRepository downloadStateRepository = new DownloadStateRepository(connectionFactory);
        IHistoryRepository historyRepository = new HistoryRepository(connectionFactory);
        IFavoritesRepository favoritesRepository = new FavoritesRepository(connectionFactory);
        IStoragePathService storagePathService = new StoragePathService();

        var releaseFilteringService = new ReleaseFilteringService();
        var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var kinopoiskClient = new KinopoiskClient(httpClient);
        var torznabClient = new TorznabClient(httpClient);
        var tmdbTorznabMediaSearchService = new TmdbTorznabMediaSearchService(
            kinopoiskClient,
            torznabClient,
            releaseFilteringService,
            settingsRepository);
        IMediaSearchService mediaSearchService = new CompositeMediaSearchService(
            tmdbTorznabMediaSearchService,
            new LegalDemoMediaSearchService(releaseFilteringService),
            settingsRepository);

        ITorrentDownloadService torrentDownloadService = new MonoTorrentDownloadService(
            downloadStateRepository,
            historyRepository,
            storagePathService,
            settingsRepository);

        var folderPickerService = new FolderPickerService();
        var posterCacheService = new PosterCacheService();

        var downloadsViewModel = new DownloadsViewModel(torrentDownloadService);
        var historyViewModel = new HistoryViewModel(historyRepository);
        var favoritesViewModel = new FavoritesViewModel(favoritesRepository);
        var settingsViewModel = new SettingsViewModel(settingsRepository);
        var searchViewModel = new SearchViewModel(
            mediaSearchService,
            settingsRepository,
            favoritesRepository,
            torrentDownloadService,
            posterCacheService,
            favoritesViewModel);

        var mainWindowViewModel = new MainWindowViewModel(
            settingsRepository,
            mediaSearchService,
            folderPickerService,
            torrentDownloadService,
            searchViewModel,
            downloadsViewModel,
            historyViewModel,
            favoritesViewModel,
            settingsViewModel);

        return new AppComposition(mainWindowViewModel, folderPickerService, torrentDownloadService);
    }

    public void Dispose()
    {
        if (_torrentDownloadService is IDisposable disposable)
            disposable.Dispose();
    }
}
