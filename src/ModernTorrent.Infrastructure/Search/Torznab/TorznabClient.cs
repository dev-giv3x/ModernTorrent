using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using ModernTorrent.Core.Models;
using ModernTorrent.Core.Search;

namespace ModernTorrent.Infrastructure.Search.Torznab;

public sealed class TorznabClient(HttpClient httpClient)
{
    private static readonly XNamespace TorznabNamespace = "http://torznab.com/schemas/2015/feed";

    public async Task<IReadOnlyList<TorznabRelease>> SearchAsync(
        string query,
        MediaKind? kind,
        string baseUrl,
        string apiKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query) || string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(apiKey))
            return [];

        var separator = baseUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        
        // Поиск по всем категориям трекера без ограничений
        var requestUri = $"{baseUrl.TrimEnd('/')}{separator}apikey={Uri.EscapeDataString(apiKey)}&t=search&q={Uri.EscapeDataString(query)}&limit=100";

        System.Console.WriteLine($"\n[TORZNAB DEBUG] Отправляем запрос к Jackett:");
        System.Console.WriteLine($"[TORZNAB DEBUG] URL: {requestUri}");

        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var document = XDocument.Load(stream);
        var channel = document.Root?.Element("channel");
        if (channel is null)
        {
            System.Console.WriteLine("[TORZNAB DEBUG] XML пустой, тег <channel> не найден.");
            return [];
        }

        var items = channel.Elements("item").ToList();
        System.Console.WriteLine($"[TORZNAB DEBUG] Jackett вернул всего сырых элементов в XML: {items.Count}");

        var releases = new List<TorznabRelease>();
        foreach (var item in items)
        {
            var release = ParseItem(item);
            if (release is not null)
            {
                releases.Add(release);
            }
        }

        System.Console.WriteLine($"[TORZNAB DEBUG] После фильтрации кодом осталось релизов: {releases.Count}\n");
        return releases;
    }

    private static TorznabRelease? ParseItem(XElement item)
    {
        var title = item.Element("title")?.Value?.Trim();
        if (string.IsNullOrWhiteSpace(title))
            return null;

        // Если магнита нет, страхуемся обычной ссылкой на .torrent файл
        var magnetUri = ExtractMagnet(item);
        if (string.IsNullOrWhiteSpace(magnetUri))
        {
            magnetUri = item.Element("link")?.Value?.Trim() 
                        ?? item.Element("enclosure")?.Attribute("url")?.Value?.Trim();
        }

        if (string.IsNullOrWhiteSpace(magnetUri))
            return null;

        // Безопасная группировка атрибутов, которая спасает от дубликатов ключей типа category
        var attrs = item.Elements(TorznabNamespace + "attr")
            .GroupBy(
                element => element.Attribute("name")?.Value ?? string.Empty, 
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First().Attribute("value")?.Value ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

        var seeders = ParseInt(attrs.GetValueOrDefault("seeders"));
        var peers = ParseInt(attrs.GetValueOrDefault("peers"));
        if (peers <= 0)
            peers = ParseInt(attrs.GetValueOrDefault("leechers"));

        var sizeBytes = ParseLong(attrs.GetValueOrDefault("size"));
        if (sizeBytes <= 0)
        {
            var enclosure = item.Element("enclosure");
            sizeBytes = ParseLong(enclosure?.Attribute("length")?.Value);
        }

        var publishedAt = DateTimeOffset.TryParse(item.Element("pubDate")?.Value, out var published)
            ? published
            : DateTimeOffset.UtcNow;

        var infoHash = attrs.GetValueOrDefault("infohash");
        var id = !string.IsNullOrWhiteSpace(infoHash)
            ? infoHash.ToLowerInvariant()
            : Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(magnetUri))).ToLowerInvariant();

        return new TorznabRelease
        {
            Id = id,
            Title = title,
            MagnetUri = magnetUri,
            Quality = QualityExtractor.Extract(title),
            SourceName = attrs.GetValueOrDefault("indexer") is { Length: > 0 } indexer ? indexer : "Torznab",
            SizeBytes = sizeBytes,
            Seeders = seeders,
            Peers = peers,
            Popularity = seeders + peers,
            PublishedAt = publishedAt
        };
    }

    private static string? ExtractMagnet(XElement item)
    {
        var link = item.Element("link")?.Value?.Trim();
        if (!string.IsNullOrWhiteSpace(link) && link.StartsWith("magnet:", StringComparison.OrdinalIgnoreCase))
            return link;

        var magnetAttr = item.Elements(TorznabNamespace + "attr")
            .FirstOrDefault(element => string.Equals(element.Attribute("name")?.Value, "magneturl", StringComparison.OrdinalIgnoreCase))
            ?.Attribute("value")?.Value;

        if (!string.IsNullOrWhiteSpace(magnetAttr))
            return magnetAttr;

        return null;
    }

    private static int ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;

    private static long ParseLong(string? value) =>
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
}

public sealed record TorznabRelease
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string MagnetUri { get; init; }
    public string Quality { get; init; } = "All";
    public string SourceName { get; init; } = "Torznab";
    public long SizeBytes { get; init; }
    public int Seeders { get; init; }
    public int Peers { get; init; }
    public int Popularity { get; init; }
    public DateTimeOffset PublishedAt { get; init; }
}