using Microsoft.Data.Sqlite;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure.Persistence;

namespace ModernTorrent.Infrastructure.Repositories;

public sealed class DownloadStateRepository(SqliteConnectionFactory connectionFactory) : IDownloadStateRepository
{
    public async Task<IReadOnlyList<DownloadItem>> GetAsync(CancellationToken cancellationToken)
    {
        var items = new List<DownloadItem>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM downloads ORDER BY added_at DESC";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(SqliteMapper.ToDownloadItem(reader));

        return items;
    }

    public async Task UpsertAsync(DownloadItem item, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO downloads (
                id, release_id, title, magnet_uri, save_directory, size_bytes, progress,
                download_speed, seeders, peers, eta_seconds, status, added_at, completed_at, last_error
            )
            VALUES (
                $id, $releaseId, $title, $magnetUri, $saveDirectory, $sizeBytes, $progress,
                $downloadSpeed, $seeders, $peers, $etaSeconds, $status, $addedAt, $completedAt, $lastError
            )
            ON CONFLICT(id) DO UPDATE SET
                release_id = excluded.release_id,
                title = excluded.title,
                magnet_uri = excluded.magnet_uri,
                save_directory = excluded.save_directory,
                size_bytes = excluded.size_bytes,
                progress = excluded.progress,
                download_speed = excluded.download_speed,
                seeders = excluded.seeders,
                peers = excluded.peers,
                eta_seconds = excluded.eta_seconds,
                status = excluded.status,
                added_at = excluded.added_at,
                completed_at = excluded.completed_at,
                last_error = excluded.last_error;
            """;
        AddDownloadParameters(command, item);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM downloads WHERE id = $id";
        command.Parameters.AddWithValue("$id", id.ToString());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddDownloadParameters(SqliteCommand command, DownloadItem item)
    {
        command.Parameters.AddWithValue("$id", item.Id.ToString());
        command.Parameters.AddWithValue("$releaseId", item.ReleaseId);
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$magnetUri", item.MagnetUri);
        command.Parameters.AddWithValue("$saveDirectory", item.SaveDirectory);
        command.Parameters.AddWithValue("$sizeBytes", item.SizeBytes);
        command.Parameters.AddWithValue("$progress", item.Progress);
        command.Parameters.AddWithValue("$downloadSpeed", item.DownloadSpeedBytesPerSecond);
        command.Parameters.AddWithValue("$seeders", item.Seeders);
        command.Parameters.AddWithValue("$peers", item.Peers);
        command.Parameters.AddWithValue("$etaSeconds", item.Eta is null ? DBNull.Value : (object)(long)item.Eta.Value.TotalSeconds);
        command.Parameters.AddWithValue("$status", item.Status.ToString());
        command.Parameters.AddWithValue("$addedAt", item.AddedAt.ToString("O"));
        command.Parameters.AddWithValue("$completedAt", item.CompletedAt is null ? DBNull.Value : item.CompletedAt.Value.ToString("O"));
        command.Parameters.AddWithValue("$lastError", item.LastError is null ? DBNull.Value : item.LastError);
    }
}
