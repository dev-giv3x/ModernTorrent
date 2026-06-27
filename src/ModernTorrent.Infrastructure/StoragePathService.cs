using ModernTorrent.Core.Services;

namespace ModernTorrent.Infrastructure;

public sealed class StoragePathService : IStoragePathService
{
    public bool IsWritable(string path)
    {
        try
        {
            EnsureDirectory(path);
            var probe = Path.Combine(path, ".modern-torrent-write-test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public string EnsureDirectory(string path)
    {
        var fullPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
        Directory.CreateDirectory(fullPath);
        return fullPath;
    }
}
