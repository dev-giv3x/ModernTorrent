using ModernTorrent.Core.Models;

namespace ModernTorrent.App.ViewModels;

public sealed class FavoriteItemViewModel(FavoriteItem item)
{
    public FavoriteItem Item { get; } = item;
    public string MediaId => item.MediaId;
    public string Title => item.Title;
    public string Year => item.Year.ToString();
    public string Rating => item.Rating.ToString("0.0");
    public string Kind => item.Kind switch
    {
        MediaKind.Movie => "Фильм",
        MediaKind.Series => "Сериал",
        MediaKind.Anime => "Аниме",
        _ => item.Kind.ToString()
    };
}
