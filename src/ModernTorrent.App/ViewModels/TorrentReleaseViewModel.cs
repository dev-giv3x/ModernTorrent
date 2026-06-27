using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;

namespace ModernTorrent.App.ViewModels;

public sealed class TorrentReleaseViewModel(TorrentRelease release)
{
    public TorrentRelease Release { get; } = release;
    public string Title => Release.Title;
    public string Quality => Release.Quality;
    public string Size => Formatters.Size(Release.SizeBytes);
    public string Seeders => Release.Seeders.ToString();
    public string Peers => Release.Peers.ToString();
    public string SourceName => Release.SourceName;
    public string Popularity => Release.Popularity.ToString();
}
