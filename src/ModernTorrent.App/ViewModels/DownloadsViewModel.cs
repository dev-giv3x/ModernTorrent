using System.Collections.ObjectModel;
using Avalonia.Threading;
using ModernTorrent.App.Mvvm;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;

namespace ModernTorrent.App.ViewModels;

public sealed class DownloadsViewModel : ViewModelBase
{
    private readonly ITorrentDownloadService _downloadService;

    public DownloadsViewModel(ITorrentDownloadService downloadService)
    {
        _downloadService = downloadService;
        _downloadService.DownloadUpdated += OnDownloadUpdated;

        PauseCommand = new AsyncRelayCommand(PauseAsync, CanPause);
        ResumeCommand = new AsyncRelayCommand(ResumeAsync, CanResume);
        RemoveCommand = new AsyncRelayCommand(RemoveAsync, parameter => parameter is DownloadItemViewModel);
        RemoveWithDataCommand = new AsyncRelayCommand(RemoveWithDataAsync, parameter => parameter is DownloadItemViewModel);
    }

    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = [];
    public AsyncRelayCommand PauseCommand { get; }
    public AsyncRelayCommand ResumeCommand { get; }
    public AsyncRelayCommand RemoveCommand { get; }
    public AsyncRelayCommand RemoveWithDataCommand { get; }

    public async Task LoadAsync()
    {
        var items = await _downloadService.GetDownloadsAsync(CancellationToken.None);
        Downloads.Clear();
        foreach (var item in items)
            Downloads.Add(new DownloadItemViewModel(item));
    }

    private void OnDownloadUpdated(object? sender, DownloadItem item)
    {
        Dispatcher.UIThread.Post(() => ApplyUpdate(item));
    }

    private void ApplyUpdate(DownloadItem item)
    {
        var existing = Downloads.FirstOrDefault(download => download.Id == item.Id);
        if (item.Status == DownloadStatus.Removed)
        {
            if (existing is not null)
                Downloads.Remove(existing);
            return;
        }

        if (existing is null)
            Downloads.Insert(0, new DownloadItemViewModel(item));
        else
            existing.Update(item);
    }

    private static bool CanPause(object? parameter) =>
        parameter is DownloadItemViewModel download && download.CanPause;

    private static bool CanResume(object? parameter) =>
        parameter is DownloadItemViewModel download && download.CanResume;

    private async Task PauseAsync(object? parameter)
    {
        if (parameter is DownloadItemViewModel download)
            await _downloadService.PauseAsync(download.Id, CancellationToken.None);
    }

    private async Task ResumeAsync(object? parameter)
    {
        if (parameter is DownloadItemViewModel download)
            await _downloadService.ResumeAsync(download.Id, CancellationToken.None);
    }

    private async Task RemoveAsync(object? parameter)
    {
        if (parameter is DownloadItemViewModel download)
            await _downloadService.RemoveAsync(download.Id, deleteData: false, CancellationToken.None);
    }

    private async Task RemoveWithDataAsync(object? parameter)
    {
        if (parameter is DownloadItemViewModel download)
            await _downloadService.RemoveAsync(download.Id, deleteData: true, CancellationToken.None);
    }
}
