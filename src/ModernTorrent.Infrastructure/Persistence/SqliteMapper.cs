using Microsoft.Data.Sqlite;
using ModernTorrent.Core.Models;

namespace ModernTorrent.Infrastructure.Persistence;

internal static class SqliteMapper
{
    public static DownloadItem ToDownloadItem(SqliteDataReader reader)
    {
        var etaSeconds = reader["eta_seconds"] as long?;
        return new DownloadItem
        {
            Id = Guid.Parse(reader.GetString(reader.GetOrdinal("id"))),
            ReleaseId = reader.GetString(reader.GetOrdinal("release_id")),
            Title = reader.GetString(reader.GetOrdinal("title")),
            MagnetUri = reader.GetString(reader.GetOrdinal("magnet_uri")),
            SaveDirectory = reader.GetString(reader.GetOrdinal("save_directory")),
            SizeBytes = reader.GetInt64(reader.GetOrdinal("size_bytes")),
            Progress = reader.GetDouble(reader.GetOrdinal("progress")),
            DownloadSpeedBytesPerSecond = reader.GetInt64(reader.GetOrdinal("download_speed")),
            Seeders = reader.GetInt32(reader.GetOrdinal("seeders")),
            Peers = reader.GetInt32(reader.GetOrdinal("peers")),
            Eta = reader.IsDBNull(reader.GetOrdinal("eta_seconds"))
                ? null
                : TimeSpan.FromSeconds(reader.GetInt64(reader.GetOrdinal("eta_seconds"))),
            Status = Enum.Parse<DownloadStatus>(reader.GetString(reader.GetOrdinal("status"))),
            AddedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("added_at"))),
            CompletedAt = reader.IsDBNull(reader.GetOrdinal("completed_at"))
                ? null
                : DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("completed_at"))),
            LastError = reader.IsDBNull(reader.GetOrdinal("last_error"))
                ? null
                : reader.GetString(reader.GetOrdinal("last_error"))
        };
    }

    public static DownloadHistoryItem ToHistoryItem(SqliteDataReader reader) => new()
    {
        Id = Guid.Parse(reader.GetString(reader.GetOrdinal("id"))),
        Title = reader.GetString(reader.GetOrdinal("title")),
        MagnetUri = reader.GetString(reader.GetOrdinal("magnet_uri")),
        SavePath = reader.GetString(reader.GetOrdinal("save_path")),
        SizeBytes = reader.GetInt64(reader.GetOrdinal("size_bytes")),
        CompletedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("completed_at"))),
        Status = Enum.Parse<DownloadStatus>(reader.GetString(reader.GetOrdinal("status")))
    };

    public static FavoriteItem ToFavoriteItem(SqliteDataReader reader) => new()
    {
        Id = Guid.Parse(reader.GetString(reader.GetOrdinal("id"))),
        MediaId = reader.GetString(reader.GetOrdinal("media_id")),
        Title = reader.GetString(reader.GetOrdinal("title")),
        PosterUrl = reader.GetString(reader.GetOrdinal("poster_url")),
        Rating = reader.GetDouble(reader.GetOrdinal("rating")),
        Year = reader.GetInt32(reader.GetOrdinal("year")),
        Kind = Enum.Parse<MediaKind>(reader.GetString(reader.GetOrdinal("kind"))),
        AddedAt = DateTimeOffset.Parse(reader.GetString(reader.GetOrdinal("added_at")))
    };
}
