using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using System.Globalization; // ← Вот эта штука всё чинит
using ModernTorrent.Core.Models;

namespace ModernTorrent.Infrastructure.Search.Kinopoisk;

public sealed class KinopoiskClient
{
    private readonly HttpClient _httpClient;

    public KinopoiskClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<KinopoiskMediaCandidate>> SearchAsync(
        string query,
        MediaKind? kind,
        string apiKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query) || string.IsNullOrWhiteSpace(apiKey))
            return [];

        var url = $"https://kinopoiskapiunofficial.tech/api/v2.1/films/search-by-keyword?keyword={Uri.EscapeDataString(query)}&page=1";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("X-API-KEY", apiKey);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var searchResponse = await response.Content.ReadFromJsonAsync<KinopoiskSearchResponse>(cancellationToken);

        if (searchResponse?.Films is null || searchResponse.Films.Count == 0)
            return [];

        var candidates = new List<KinopoiskMediaCandidate>();
        foreach (var film in searchResponse.Films.Take(16))
        {
            var candidate = MapFilm(film, kind);
            if (candidate is not null) candidates.Add(candidate);
        }
        return candidates;
    }

    private KinopoiskMediaCandidate? MapFilm(KinopoiskFilm film, MediaKind? requestedKind)
    {
        var kind = DetermineKind(film);
        if (!kind.HasValue || (requestedKind.HasValue && kind.Value != requestedKind.Value))
            return null;

        var title = film.NameRu ?? film.NameEn ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title)) return null;

        // Парсинг года
        int year = 0;
        if (!string.IsNullOrWhiteSpace(film.Year))
            int.TryParse(film.Year.Split('-')[0].Trim(), out year);

        // Парсинг рейтинга
        double rating = 0;
        if (!string.IsNullOrWhiteSpace(film.Rating))
        {
            var cleanRating = film.Rating.Replace("%", "").Trim().Replace(',', '.');
            double.TryParse(cleanRating, NumberStyles.Any, CultureInfo.InvariantCulture, out rating);
        }

        return new KinopoiskMediaCandidate
        {
            Id = $"kp-{film.FilmId}",
            Title = title,
            OriginalTitle = film.NameEn,
            Kind = kind.Value,
            Year = year,
            Rating = rating,
            Description = film.Description ?? "Описание недоступно.",
            PosterUrl = film.PosterUrl ?? string.Empty,
            Genres = film.Genres?.Select(g => g.GenreName).Where(g => !string.IsNullOrWhiteSpace(g)).ToList() ?? [],
            SearchQuery = year > 0 ? $"{title} {year}" : title
        };
    }
    
    public async Task<IReadOnlyList<KinopoiskMediaCandidate>> GetPopularCatalogAsync(
    MediaKind? kind,
    string apiKey,
    CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(apiKey)) return [];

    var collectionType = kind switch
    {
        MediaKind.Movie => "TOP_POPULAR_MOVIES",
        MediaKind.Series => "TOP_250_TV_SHOWS",
        _ => "TOP_POPULAR_ALL"
    };

    var candidates = new List<KinopoiskMediaCandidate>();

    // ХОЧЕШЬ БОЛЬШЕ? Просто поменяй 4 на 5 или 6. 
    // 4 страницы = 80 фильмов. Для стартового экрана — идеальный жир.
    for (int page = 1; page <= 4; page++)
    {
        try
        {
            var url = $"https://kinopoiskapiunofficial.tech/api/v2.2/films/collections?type={collectionType}&page={page}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("X-API-KEY", apiKey);

            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            // Если API устал или страницы кончились — отдаем то, что успели собрать
            if (!response.IsSuccessStatusCode) break; 

            var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
            var json = JsonNode.Parse(jsonString);
            var items = json?["items"]?.AsArray();

            if (items == null || items.Count == 0) break;

            foreach (var item in items)
            {
                var id = item["kinopoiskId"]?.ToString() ?? "";
                var title = item["nameRu"]?.ToString() ?? item["nameEn"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(id)) continue;

                int.TryParse(item["year"]?.ToString(), out int year);
                double.TryParse(item["ratingKinopoisk"]?.ToString()?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double rating);

                candidates.Add(new KinopoiskMediaCandidate
                {
                    Id = $"kp-{id}",
                    Title = title,
                    OriginalTitle = item["nameEn"]?.ToString(),
                    Kind = kind ?? MediaKind.Movie,
                    Year = year,
                    Rating = rating,
                    Description = "Популярное.",
                    PosterUrl = item["posterUrl"]?.ToString() ?? "",
                    SearchQuery = year > 0 ? $"{title} {year}" : title
                });
            }
        }
        catch (System.Exception ex)
        {
            System.Console.WriteLine($"[WARN] Не удалось загрузить {page} страницу каталога: {ex.Message}");
            // Не падаем, а пытаемся загрузить следующую страницу
            continue; 
        }
    }

    return candidates;
}

    private MediaKind? DetermineKind(KinopoiskFilm film)
    {
        bool isAnime = film.Genres?.Any(g => g.GenreName.Contains("аниме", StringComparison.OrdinalIgnoreCase)) == true ||
                       film.Countries?.Any(c => c.CountryName.Contains("япония", StringComparison.OrdinalIgnoreCase)) == true;

        if (isAnime) return MediaKind.Anime;

        return film.Type?.ToUpperInvariant() switch
        {
            "FILM" => MediaKind.Movie,
            "TV_SERIES" or "MINI_SERIES" => MediaKind.Series,
            _ => null
        };
    }
}



internal sealed class KinopoiskSearchResponse
{
    [JsonPropertyName("films")]
    public List<KinopoiskFilm> Films { get; init; } = [];
}

internal sealed class KinopoiskFilm
{
    [JsonPropertyName("filmId")]
    public int FilmId { get; init; }

    [JsonPropertyName("nameRu")]
    public string? NameRu { get; init; }

    [JsonPropertyName("nameEn")]
    public string? NameEn { get; init; }

    [JsonPropertyName("year")]
    public string? Year { get; init; }

    [JsonPropertyName("rating")]
    public string? Rating { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("posterUrl")]
    public string? PosterUrl { get; init; }

    [JsonPropertyName("genres")]
    public List<Genre>? Genres { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("countries")]
    public List<Country>? Countries { get; init; }
}

internal sealed class Genre
{
    [JsonPropertyName("genre")]
    public string GenreName { get; init; } = string.Empty;
}

internal sealed class Country
{
    [JsonPropertyName("country")]
    public string CountryName { get; init; } = string.Empty;
}

public sealed record KinopoiskMediaCandidate
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? OriginalTitle { get; init; }
    public MediaKind Kind { get; init; }
    public int Year { get; init; }
    public double Rating { get; init; }
    public IReadOnlyList<string> Genres { get; init; } = [];
    public string Description { get; init; } = string.Empty;
    public string PosterUrl { get; init; } = string.Empty;
    public string SearchQuery { get; init; } = string.Empty;
}