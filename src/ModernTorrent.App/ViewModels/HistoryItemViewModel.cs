using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;

namespace ModernTorrent.App.ViewModels;

public sealed class HistoryItemViewModel(DownloadHistoryItem item)
{
    public Guid Id => item.Id;
    public string Title => item.Title;
    public string Size => Formatters.Size(item.SizeBytes);
    public string CompletedAt => item.CompletedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
    public string SavePath => item.SavePath;
}
