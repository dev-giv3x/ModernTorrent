using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using ModernTorrent.App.Mvvm;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;



namespace ModernTorrent.App.ViewModels;

public sealed class MediaDetailsViewModel : ViewModelBase
{
    private readonly ITorrentDownloadService _downloadService;
    private readonly IMediaSearchService _mediaSearchService;
    private readonly ISettingsRepository _settingsRepository;
    private readonly Action _goBack;
    private bool _isFavorite;
    private string _statusMessage = string.Empty;

    public MediaItem Media { get; }
    public Bitmap? PosterImage { get; }
    
    // Используем твой родной TorrentReleaseViewModel вместо заглушек-строк
    public ObservableCollection<TorrentReleaseViewModel> Torrents { get; } = [];

    // Быстрые биндинги для интерфейса
    public string Title => Media.Title;
    // public string Description => Media.Description ?? "Описание отсутствует.";
    public string Year => Media.Year > 0 ? Media.Year.ToString() : "----";
    public string Rating => Media.Rating > 0 ? Media.Rating.ToString("0.0") : "—";

    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public AsyncRelayCommand GoBackCommand { get; }
    public AsyncRelayCommand DownloadReleaseCommand { get; }    public RelayCommand ToggleFavoriteCommand { get; }

    public MediaDetailsViewModel(
        MediaItem media, 
        Bitmap? poster, 
        ITorrentDownloadService downloadService,
        IMediaSearchService mediaSearchService,
        ISettingsRepository settingsRepository,
        Action goBack)
    {
        Media = media;
        PosterImage = poster;
        _downloadService = downloadService;
        _mediaSearchService = mediaSearchService;
        _settingsRepository = settingsRepository;
        _goBack = goBack;

        GoBackCommand = new AsyncRelayCommand(_ => { _goBack(); return Task.CompletedTask; });
        ToggleFavoriteCommand = new RelayCommand(_ => IsFavorite = !IsFavorite);
        DownloadReleaseCommand = new AsyncRelayCommand(DownloadReleaseAsync);
        if (Media.Releases != null)
        {
            foreach (var release in Media.Releases)
            {
                Torrents.Add(new TorrentReleaseViewModel(release));
            }
        }
    }
    
    private string? _customDescription;
    public string Description
    {
        get => _customDescription ?? Media.Description ?? "Описание отсутствует.";
        set => SetProperty(ref _customDescription, value);
    }

// 2. Обновляем метод инициализации
    public async Task InitializeAsync()
    {
        // Если торрентов нет (пришли с главной), запускаем фоновый поиск
        if (Torrents.Count == 0)
        {
            StatusMessage = "Ищем раздачи...";
        
            // Передаем правильный фильтр, который теперь работает без багов
            var searchResults = await _mediaSearchService.SearchAsync(
                new SearchFilter { Query = Media.Title }, 
                CancellationToken.None
            );
        
            var foundMedia = searchResults.FirstOrDefault();
            if (foundMedia != null)
            {
                // ЕСЛИ ПРИШЛИ С ГЛАВНОЙ: вытаскиваем полноценное описание, которое нашел поиск
                if (string.IsNullOrEmpty(Media.Description) && !string.IsNullOrEmpty(foundMedia.Description))
                {
                    Description = foundMedia.Description; // UI мгновенно обновится
                }

                // Накатываем торренты
                if (foundMedia.Releases != null)
                {
                    foreach (var release in foundMedia.Releases)
                    {
                        Torrents.Add(new TorrentReleaseViewModel(release));
                    }
                }
                StatusMessage = Torrents.Count > 0 ? "" : "Раздачи не найдены";
            }
            else
            {
                StatusMessage = "Раздачи не найдены";
            }
        }
    }

    private async Task DownloadReleaseAsync(object? parameter)
    {
        // Безопасно кастуем object в твой TorrentReleaseViewModel
        if (parameter is not TorrentReleaseViewModel releaseViewModel) 
            return;

        try
        {
            StatusMessage = "Добавление торрента в очередь...";
            var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        
            // Передаем чистый релиз в сервис
            await _downloadService.EnqueueAsync(releaseViewModel.Release, settings.SaveDirectory, CancellationToken.None);
        
            StatusMessage = $"Загрузка успешно запущена!";
        }
        catch (System.Exception ex)
        {
            StatusMessage = $"Ошибка при запуске: {ex.Message}";
        }
    }
}