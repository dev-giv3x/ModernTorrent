using System.Text.Json;
using Microsoft.Data.Sqlite;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure.Persistence;

namespace ModernTorrent.Infrastructure.Repositories;

public sealed class SettingsRepository(SqliteConnectionFactory connectionFactory) : ISettingsRepository
{
    private const string SettingsKey = "app_settings";

    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $key";
        command.Parameters.AddWithValue("$key", SettingsKey);

        var value = await command.ExecuteScalarAsync(cancellationToken) as string;
        if (string.IsNullOrWhiteSpace(value))
            return new AppSettings();

        return JsonSerializer.Deserialize<AppSettings>(value) ?? new AppSettings();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO settings (key, value)
            VALUES ($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$key", SettingsKey);
        command.Parameters.AddWithValue("$value", JsonSerializer.Serialize(settings));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
