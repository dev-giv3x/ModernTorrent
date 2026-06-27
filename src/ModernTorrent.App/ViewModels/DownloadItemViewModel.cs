using ModernTorrent.App.Mvvm;
using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;

namespace ModernTorrent.App.ViewModels;

public sealed class DownloadItemViewModel(DownloadItem item) : ViewModelBase
{
    private DownloadItem _item = item;

    public Guid Id => _item.Id;
    public DownloadItem Item => _item;
    public string Title => _item.Title;
    public double Progress => _item.Progress;
    public string ProgressText => $"{_item.Progress:0.0}%";
    public string SpeedText => Formatters.Speed(_item.DownloadSpeedBytesPerSecond);
    public string SizeText => Formatters.Size(_item.SizeBytes);
    public string EtaText => Formatters.Eta(_item.Eta);
    public string SeedPeerText => $"{_item.Seeders} сидов / {_item.Peers} пиров";
    public string SaveDirectory => _item.SaveDirectory;
    public string StatusText => _item.Status switch
    {
        DownloadStatus.Queued => "В очереди",
        DownloadStatus.Downloading => "Загрузка",
        DownloadStatus.Paused => "Пауза",
        DownloadStatus.Completed => "Готово",
        DownloadStatus.Error => "Ошибка",
        DownloadStatus.Removed => "Удалено",
        _ => _item.Status.ToString()
    };
    public bool CanPause => _item.Status == DownloadStatus.Downloading;
    public bool CanResume => _item.Status is DownloadStatus.Paused or DownloadStatus.Queued or DownloadStatus.Error;
    public bool HasError => _item.Status == DownloadStatus.Error && !string.IsNullOrWhiteSpace(_item.LastError);
    public string? LastError => _item.LastError;

    public void Update(DownloadItem item)
    {
        _item = item;
        OnPropertyChanged(nameof(Item));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(SpeedText));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(EtaText));
        OnPropertyChanged(nameof(SeedPeerText));
        OnPropertyChanged(nameof(SaveDirectory));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanPause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(LastError));
    }
}
