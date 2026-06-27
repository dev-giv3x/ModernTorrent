using Microsoft.Data.Sqlite;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure.Persistence;

namespace ModernTorrent.Infrastructure.Repositories;

public sealed class HistoryRepository(SqliteConnectionFactory connectionFactory) : IHistoryRepository
{
    public async Task<IReadOnlyList<DownloadHistoryItem>> GetAsync(CancellationToken cancellationToken)
    {
        var items = new List<DownloadHistoryItem>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM history ORDER BY completed_at DESC";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(SqliteMapper.ToHistoryItem(reader));

        return items;
    }

    public async Task AddAsync(DownloadHistoryItem item, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO history (id, title, magnet_uri, save_path, size_bytes, completed_at, status)
            VALUES ($id, $title, $magnetUri, $savePath, $sizeBytes, $completedAt, $status);
            """;
        command.Parameters.AddWithValue("$id", item.Id.ToString());
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$magnetUri", item.MagnetUri);
        command.Parameters.AddWithValue("$savePath", item.SavePath);
        command.Parameters.AddWithValue("$sizeBytes", item.SizeBytes);
        command.Parameters.AddWithValue("$completedAt", item.CompletedAt.ToString("O"));
        command.Parameters.AddWithValue("$status", item.Status.ToString());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task ClearAsync(CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM history";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
