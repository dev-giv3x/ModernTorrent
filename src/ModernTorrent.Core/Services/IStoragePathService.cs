namespace ModernTorrent.Core.Services;

public interface IStoragePathService
{
    bool IsWritable(string path);
    string EnsureDirectory(string path);
}
