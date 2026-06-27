using Microsoft.Data.Sqlite;

namespace ModernTorrent.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory
{
    public SqliteConnection CreateConnection()
    {
        AppDataPaths.Ensure();
        return new SqliteConnection($"Data Source={AppDataPaths.DatabasePath}");
    }
}
