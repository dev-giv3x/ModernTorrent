using Microsoft.Data.Sqlite;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Services;
using ModernTorrent.Infrastructure.Persistence;

namespace ModernTorrent.Infrastructure.Repositories;

public sealed class FavoritesRepository(SqliteConnectionFactory connectionFactory) : IFavoritesRepository
{
    public async Task<IReadOnlyList<FavoriteItem>> GetAsync(CancellationToken cancellationToken)
    {
        var items = new List<FavoriteItem>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM favorites ORDER BY added_at DESC";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(SqliteMapper.ToFavoriteItem(reader));

        return items;
    }

    public async Task AddOrUpdateAsync(FavoriteItem item, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO favorites (id, media_id, title, poster_url, rating, year, kind, added_at)
            VALUES ($id, $mediaId, $title, $posterUrl, $rating, $year, $kind, $addedAt)
            ON CONFLICT(media_id) DO UPDATE SET
                title = excluded.title,
                poster_url = excluded.poster_url,
                rating = excluded.rating,
                year = excluded.year,
                kind = excluded.kind;
            """;
        command.Parameters.AddWithValue("$id", item.Id.ToString());
        command.Parameters.AddWithValue("$mediaId", item.MediaId);
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$posterUrl", item.PosterUrl);
        command.Parameters.AddWithValue("$rating", item.Rating);
        command.Parameters.AddWithValue("$year", item.Year);
        command.Parameters.AddWithValue("$kind", item.Kind.ToString());
        command.Parameters.AddWithValue("$addedAt", item.AddedAt.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveAsync(string mediaId, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM favorites WHERE media_id = $mediaId";
        command.Parameters.AddWithValue("$mediaId", mediaId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
