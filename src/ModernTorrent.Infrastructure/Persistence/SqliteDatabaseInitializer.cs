using Microsoft.Data.Sqlite;

namespace ModernTorrent.Infrastructure.Persistence;

public sealed class SqliteDatabaseInitializer(SqliteConnectionFactory connectionFactory)
{
    public void Initialize()
    {
        using var connection = connectionFactory.CreateConnection();
        connection.Open();

        Execute(connection, """
            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY NOT NULL,
                value TEXT NOT NULL
            );
            """);

        Execute(connection, """
            CREATE TABLE IF NOT EXISTS downloads (
                id TEXT PRIMARY KEY NOT NULL,
                release_id TEXT NOT NULL,
                title TEXT NOT NULL,
                magnet_uri TEXT NOT NULL,
                save_directory TEXT NOT NULL,
                size_bytes INTEGER NOT NULL,
                progress REAL NOT NULL,
                download_speed INTEGER NOT NULL,
                seeders INTEGER NOT NULL,
                peers INTEGER NOT NULL,
                eta_seconds INTEGER NULL,
                status TEXT NOT NULL,
                added_at TEXT NOT NULL,
                completed_at TEXT NULL,
                last_error TEXT NULL
            );
            """);

        Execute(connection, """
            CREATE TABLE IF NOT EXISTS history (
                id TEXT PRIMARY KEY NOT NULL,
                title TEXT NOT NULL,
                magnet_uri TEXT NOT NULL,
                save_path TEXT NOT NULL,
                size_bytes INTEGER NOT NULL,
                completed_at TEXT NOT NULL,
                status TEXT NOT NULL
            );
            """);

        Execute(connection, """
            CREATE TABLE IF NOT EXISTS favorites (
                id TEXT PRIMARY KEY NOT NULL,
                media_id TEXT NOT NULL UNIQUE,
                title TEXT NOT NULL,
                poster_url TEXT NOT NULL,
                rating REAL NOT NULL,
                year INTEGER NOT NULL,
                kind TEXT NOT NULL,
                added_at TEXT NOT NULL
            );
            """);
    }

    private static void Execute(SqliteConnection connection, string commandText)
    {
        using var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.ExecuteNonQuery();
    }
}
