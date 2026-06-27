using ModernTorrent.App.Mvvm;
using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;

namespace ModernTorrent.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly IMediaSearchService _mediaSearchService;
    private readonly FolderPickerService _folderPickerService;
    private readonly ITorrentDownloadService _downloadService;
    private ViewModelBase _currentPage;
    private string _activeSection = "Поиск";
    private string _saveDirectory = string.Empty;

    public MainWindowViewModel(
        ISettingsRepository settingsRepository,
        IMediaSearchService mediaSearchService,
        FolderPickerService folderPickerService,
        ITorrentDownloadService downloadService,
        SearchViewModel searchViewModel,
        DownloadsViewModel downloadsViewModel,
        HistoryViewModel historyViewModel,
        FavoritesViewModel favoritesViewModel,
        SettingsViewModel settingsViewModel)
    {
        _settingsRepository = settingsRepository;
        _folderPickerService = folderPickerService;
        _downloadService = downloadService;
        _mediaSearchService = mediaSearchService;
        Search = searchViewModel;
        Downloads = downloadsViewModel;
        History = historyViewModel;
        Favorites = favoritesViewModel;
        Settings = settingsViewModel;
        _currentPage = Search;

        NavigateCommand = new AsyncRelayCommand(NavigateAsync);
        ChooseFolderCommand = new AsyncRelayCommand(_ => ChooseFolderAsync());
    
        // ПОДПИСКА ДОЛЖНА БЫТЬ ТУТ:
        Search.MediaSelected += (media, poster) =>
        {
            CurrentPage = new MediaDetailsViewModel(
                media, 
                poster, 
                _downloadService,       // 3. Сервис загрузок
                _mediaSearchService,    // 4. ВОТ ЭТОГО НЕ ХВАТАЛО! Прокидываем сервис поиска
                _settingsRepository,    // 5. Репозиторий настроек
                () => CurrentPage = Search // 6. Экшен возврата
            );
        };
    }
    

    public SearchViewModel Search { get; }
    public DownloadsViewModel Downloads { get; }
    public HistoryViewModel History { get; }
    public FavoritesViewModel Favorites { get; }
    public SettingsViewModel Settings { get; }
    public AsyncRelayCommand NavigateCommand { get; }
    public AsyncRelayCommand ChooseFolderCommand { get; }
    
    

    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public string ActiveSection
    {
        get => _activeSection;
        private set => SetProperty(ref _activeSection, value);
    }

    public string SaveDirectory
    {
        get => _saveDirectory;
        set => SetProperty(ref _saveDirectory, value);
    }

    public async Task InitializeAsync()
    {
        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        SaveDirectory = settings.SaveDirectory;
        await Settings.LoadAsync();
        await _downloadService.InitializeAsync(CancellationToken.None);
        await Search.InitializeAsync();
        await Downloads.LoadAsync();
        await History.LoadAsync();
        await Favorites.LoadAsync();
        
    }

    private async Task NavigateAsync(object? parameter)
    {
        var section = parameter?.ToString() ?? "Поиск";
        ActiveSection = section;
        CurrentPage = section switch
        {
            "Загрузки" => Downloads,
            "История" => History,
            "Избранное" => Favorites,
            "Настройки" => Settings,
            _ => Search
        };

        if (CurrentPage == History)
            await History.LoadAsync();
        else if (CurrentPage == Favorites)
            await Favorites.LoadAsync();
        else if (CurrentPage == Settings)
            await Settings.LoadAsync();
        else if (CurrentPage == Downloads)
            await Downloads.LoadAsync();
    }

    private async Task ChooseFolderAsync()
    {
        var selected = await _folderPickerService.PickFolderAsync(SaveDirectory);
        if (string.IsNullOrWhiteSpace(selected))
            return;

        SaveDirectory = selected;
        Settings.SaveDirectory = selected;
        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        await _settingsRepository.SaveAsync(settings with { SaveDirectory = SaveDirectory }, CancellationToken.None);
    }
    
    
}
