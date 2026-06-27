namespace ModernTorrent.Infrastructure;

public static class AppDataPaths
{
    public static string BaseDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ModernTorrent");

    public static string DatabasePath => Path.Combine(BaseDirectory, "modern-torrent.sqlite");
    public static string TorrentCacheDirectory => Path.Combine(BaseDirectory, "torrent-cache");
    public static string PosterCacheDirectory => Path.Combine(BaseDirectory, "poster-cache");

    public static void Ensure()
    {
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(TorrentCacheDirectory);
        Directory.CreateDirectory(PosterCacheDirectory);
    }
}
