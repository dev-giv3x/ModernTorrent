using System.Collections.ObjectModel;
using ModernTorrent.App.Mvvm;
using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using Avalonia.Media.Imaging;

namespace ModernTorrent.App.ViewModels;

public sealed class SearchViewModel : ViewModelBase
{
    private readonly IMediaSearchService _mediaSearchService;
    private readonly ISettingsRepository _settingsRepository;
    private readonly IFavoritesRepository _favoritesRepository;
    private readonly ITorrentDownloadService _downloadService;
    private readonly PosterCacheService _posterCacheService;
    private readonly FavoritesViewModel _favoritesViewModel;
    private string _query = string.Empty;
    private string _selectedQuality = "1080p";
    private int _minSeeders = 1;
    private double? _minSizeGb;
    private double? _maxSizeGb;
    private MediaKind? _selectedKind;
    private SortMode _selectedSortMode = SortMode.Popularity;
    private MediaCardViewModel? _selectedMedia;
    private string _statusMessage = "По умолчанию включен фильтр 1080p и исключены CAM/TS/Screeners.";
    private string _manualTitle = "Пользовательская раздача";
    private string _manualMagnetUri = string.Empty;

    public SearchViewModel(
        IMediaSearchService mediaSearchService,
        ISettingsRepository settingsRepository,
        IFavoritesRepository favoritesRepository,
        ITorrentDownloadService downloadService,
        PosterCacheService posterCacheService,
        FavoritesViewModel favoritesViewModel)
    {
        _mediaSearchService = mediaSearchService;
        _settingsRepository = settingsRepository;
        _favoritesRepository = favoritesRepository;
        _downloadService = downloadService;
        _posterCacheService = posterCacheService;
        _favoritesViewModel = favoritesViewModel;

        SearchCommand = new AsyncRelayCommand(_ => SearchAsync());
        SetKindCommand = new AsyncRelayCommand(SetKindAsync);
        SelectMediaCommand = new RelayCommand(parameter => SelectMedia(parameter as MediaCardViewModel));
        DownloadReleaseCommand = new AsyncRelayCommand(DownloadReleaseAsync, parameter => parameter is TorrentReleaseViewModel);
        AddManualMagnetCommand = new AsyncRelayCommand(_ => AddManualMagnetAsync());
        FavoriteSelectedCommand = new AsyncRelayCommand(_ => FavoriteSelectedAsync(), _ => SelectedMedia is not null);
        OpenMediaDetailsCommand = new RelayCommand(parameter => OpenMediaDetails(parameter as MediaCardViewModel));
        
    }
    
    public event Action<MediaItem, Bitmap?>? MediaSelected;

    public void OpenMediaDetails(MediaCardViewModel card)
    {
        if (card == null) return;
    
        System.Console.WriteLine($"[DEBUG] Кликнули по карточке: {card.Title}");
    
        MediaSelected?.Invoke(card.Media, card.PosterImage);
    }
    

    public ObservableCollection<MediaCardViewModel> Results { get; } = [];
    public ObservableCollection<TorrentReleaseViewModel> SelectedReleases { get; } = [];
    public ObservableCollection<string> QualityOptions { get; } = ["1080p", "2160p", "720p", "All"];
    public ObservableCollection<SortMode> SortModes { get; } = [SortMode.Popularity, SortMode.Rating, SortMode.Size, SortMode.Seeders];

    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand SetKindCommand { get; }
    public RelayCommand SelectMediaCommand { get; }
    
    public RelayCommand OpenMediaDetailsCommand { get; }
    
    public AsyncRelayCommand DownloadReleaseCommand { get; }
    public AsyncRelayCommand AddManualMagnetCommand { get; }
    public AsyncRelayCommand FavoriteSelectedCommand { get; }

    public string Query
    {
        get => _query;
        set => SetProperty(ref _query, value);
    }

    public string SelectedQuality
    {
        get => _selectedQuality;
        set => SetProperty(ref _selectedQuality, value);
    }

    public int MinSeeders
    {
        get => _minSeeders;
        set => SetProperty(ref _minSeeders, Math.Max(0, value));
    }

    public double? MinSizeGb
    {
        get => _minSizeGb;
        set => SetProperty(ref _minSizeGb, value is null or < 0 ? null : value);
    }

    public double? MaxSizeGb
    {
        get => _maxSizeGb;
        set => SetProperty(ref _maxSizeGb, value is null or < 0 ? null : value);
    }

    public MediaKind? SelectedKind
    {
        get => _selectedKind;
        set => SetProperty(ref _selectedKind, value);
    }

    public SortMode SelectedSortMode
    {
        get => _selectedSortMode;
        set => SetProperty(ref _selectedSortMode, value);
    }

    public MediaCardViewModel? SelectedMedia
    {
        get => _selectedMedia;
        private set
        {
            if (SetProperty(ref _selectedMedia, value))
            {
                OnPropertyChanged(nameof(HasSelectedMedia));
                FavoriteSelectedCommand.RaiseCanExecuteChanged();
                RefreshSelectedReleases();
                UpdateSelectionState();
            }
        }
    }

    public bool HasSelectedMedia => SelectedMedia is not null;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string ManualTitle
    {
        get => _manualTitle;
        set => SetProperty(ref _manualTitle, value);
    }

    public string ManualMagnetUri
    {
        get => _manualMagnetUri;
        set => SetProperty(ref _manualMagnetUri, value);
    }

    public async Task InitializeAsync()
    {
        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        SelectedQuality = settings.DefaultQuality;
        MinSeeders = settings.MinSeeders;
        StatusMessage = settings.IsSearchConfigured && !settings.UseDemoCatalog
            ? "Подключен поиск Кинопоиск + Torznab. Введите запрос и нажмите «Поиск»."
            : "Демо-каталог активен. Настройте Jackett и TMDB в разделе «Настройки».";
        await SearchAsync();
    }

    private async Task SetKindAsync(object? parameter)
    {
        SelectedKind = parameter switch
        {
            MediaKind kind => kind,
            _ => null
        };
        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        System.Console.WriteLine($"\n[DEBUG] === start ===");
        System.Console.WriteLine($"[DEBUG] request: '{Query}'");
        System.Console.WriteLine($"[DEBUG] filter: '{SelectedQuality}'");
    
        StatusMessage = "Поиск...";
        var filter = new SearchFilter
        {
            Query = Query,
            Kind = SelectedKind,
            Quality = SelectedQuality,
            MinSeeders = MinSeeders,
            MinSizeBytes = MinSizeGb is null ? null : (long)(MinSizeGb.Value * 1024 * 1024 * 1024),
            MaxSizeBytes = MaxSizeGb is null ? null : (long)(MaxSizeGb.Value * 1024 * 1024 * 1024),
            SortMode = SelectedSortMode
        };

        try
        {
            // Дергаем сетевой сервис
            var results = await _mediaSearchService.SearchAsync(filter, CancellationToken.None);
        
            System.Console.WriteLine($"[DEBUG] True response: {results.Count}");

            Results.Clear();
            SelectedMedia = null;

            foreach (var item in results)
            {
                var viewModel = new MediaCardViewModel(item, _posterCacheService);
                Results.Add(viewModel);
                _ = viewModel.LoadPosterAsync(CancellationToken.None);
            }

            SelectMedia(Results.FirstOrDefault());
            StatusMessage = Results.Count == 0
                ? "Ничего не найдено с текущими фильтрами."
                : $"Найдено: {Results.Count}";
        }
        catch (System.Exception ex)
        {
            // Если тут что-то падает — мы наконец-то это увидим
            System.Console.WriteLine($"[ERROR] Ошибка внутри _mediaSearchService!");
            System.Console.WriteLine($"[ERROR] Тип ошибки: {ex.GetType().Name}");
            System.Console.WriteLine($"[ERROR] Сообщение: {ex.Message}");
            System.Console.WriteLine($"[ERROR] Стек: {ex.StackTrace}");
        
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    
        System.Console.WriteLine($"[DEBUG] === search stop ===\n");
    }

    private void SelectMedia(MediaCardViewModel? media)
    {
        SelectedMedia = media;
    }

    private void UpdateSelectionState()
    {
        foreach (var card in Results)
            card.IsSelected = card == SelectedMedia;
    }

    private void RefreshSelectedReleases()
    {
        SelectedReleases.Clear();
        if (SelectedMedia is null)
            return;

        foreach (var release in SelectedMedia.Media.Releases)
            SelectedReleases.Add(new TorrentReleaseViewModel(release));
    }

    private async Task DownloadReleaseAsync(object? parameter)
    {
        if (parameter is not TorrentReleaseViewModel releaseViewModel)
            return;

        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        await _downloadService.EnqueueAsync(releaseViewModel.Release, settings.SaveDirectory, CancellationToken.None);
        StatusMessage = "Раздача добавлена в очередь загрузок.";
    }

    private async Task AddManualMagnetAsync()
    {
        if (string.IsNullOrWhiteSpace(ManualMagnetUri) || !ManualMagnetUri.StartsWith("magnet:", StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = "Введите корректную magnet-ссылку.";
            return;
        }

        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        await _downloadService.EnqueueMagnetAsync(ManualTitle, ManualMagnetUri, settings.SaveDirectory, CancellationToken.None);
        ManualMagnetUri = string.Empty;
        StatusMessage = "Magnet-ссылка добавлена в очередь.";
    }

    private async Task FavoriteSelectedAsync()
    {
        if (SelectedMedia is null)
            return;

        await _favoritesRepository.AddOrUpdateAsync(new FavoriteItem
        {
            MediaId = SelectedMedia.Media.Id,
            Title = SelectedMedia.Media.Title,
            PosterUrl = SelectedMedia.Media.PosterUrl,
            Rating = SelectedMedia.Media.Rating,
            Year = SelectedMedia.Media.Year,
            Kind = SelectedMedia.Media.Kind
        }, CancellationToken.None);

        await _favoritesViewModel.LoadAsync();
        StatusMessage = "Добавлено в избранное.";
    }
    
    
}
