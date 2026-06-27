using ModernTorrent.App.Mvvm;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;

namespace ModernTorrent.App.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsRepository _settingsRepository;
    private string _saveDirectory = string.Empty;
    private string _defaultQuality = "All";
    private int _minSeeders = 1;
    private int _maxConcurrentDownloads = 3;
    private string _tmdbApiKey = string.Empty;
    private string _torznabBaseUrl = string.Empty;
    private string _torznabApiKey = string.Empty;
    private bool _useDemoCatalog = true;
    private string _statusMessage = string.Empty;

    public SettingsViewModel(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
        SaveCommand = new AsyncRelayCommand(_ => SaveAsync());
    }

    public AsyncRelayCommand SaveCommand { get; }

    public string SaveDirectory
    {
        get => _saveDirectory;
        set => SetProperty(ref _saveDirectory, value);
    }

    public string DefaultQuality
    {
        get => _defaultQuality;
        set => SetProperty(ref _defaultQuality, value);
    }

    public int MinSeeders
    {
        get => _minSeeders;
        set => SetProperty(ref _minSeeders, Math.Max(0, value));
    }

    public int MaxConcurrentDownloads
    {
        get => _maxConcurrentDownloads;
        set => SetProperty(ref _maxConcurrentDownloads, Math.Max(0, value));
    }

    public string TmdbApiKey
    {
        get => _tmdbApiKey;
        set => SetProperty(ref _tmdbApiKey, value);
    }

    public string TorznabBaseUrl
    {
        get => _torznabBaseUrl;
        set => SetProperty(ref _torznabBaseUrl, value);
    }

    public string TorznabApiKey
    {
        get => _torznabApiKey;
        set => SetProperty(ref _torznabApiKey, value);
    }

    public bool UseDemoCatalog
    {
        get => _useDemoCatalog;
        set => SetProperty(ref _useDemoCatalog, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public async Task LoadAsync()
    {
        var settings = await _settingsRepository.GetAsync(CancellationToken.None);
        SaveDirectory = settings.SaveDirectory;
        DefaultQuality = settings.DefaultQuality;
        MinSeeders = settings.MinSeeders;
        MaxConcurrentDownloads = settings.MaxConcurrentDownloads;
        TmdbApiKey = settings.KinopoiskApiKey;
        TorznabBaseUrl = settings.TorznabBaseUrl;
        TorznabApiKey = settings.TorznabApiKey;
        UseDemoCatalog = settings.UseDemoCatalog || !settings.IsSearchConfigured;
    }

    public async Task SaveAsync()
    {
        var current = await _settingsRepository.GetAsync(CancellationToken.None);
        var updated = current with
        {
            SaveDirectory = SaveDirectory,
            DefaultQuality = DefaultQuality,
            MinSeeders = MinSeeders,
            MaxConcurrentDownloads = MaxConcurrentDownloads,
            KinopoiskApiKey = TmdbApiKey.Trim(),
            TorznabBaseUrl = TorznabBaseUrl.Trim(),
            TorznabApiKey = TorznabApiKey.Trim(),
            UseDemoCatalog = UseDemoCatalog
        };

        await _settingsRepository.SaveAsync(updated, CancellationToken.None);
        StatusMessage = updated.IsSearchConfigured && !updated.UseDemoCatalog
            ? "Настройки сохранены. Поиск через Кинопоиск + Torznab активен."
            : "Настройки сохранены. Используется демо-каталог.";
    }
}
