using Avalonia.Media.Imaging;
using ModernTorrent.App.Mvvm;
using ModernTorrent.App.Services;
using ModernTorrent.Core.Models;

namespace ModernTorrent.App.ViewModels;

public sealed class MediaCardViewModel(MediaItem media, PosterCacheService posterCacheService) : ViewModelBase
{
    private Bitmap? _posterImage;
    private bool _isSelected;

    public MediaItem Media { get; } = media;
    public string Id => Media.Id;
    public string Title => Media.Title;
    public string Year => Media.Year.ToString();
    public string Kind => Media.Kind switch
    {
        MediaKind.Movie => "Фильм",
        MediaKind.Series => "Сериал",
        MediaKind.Anime => "Аниме",
        _ => Media.Kind.ToString()
    };
    public string Rating => Media.Rating.ToString("0.0");
    public string GenresText => Media.GenresText;
    public string Description => Media.Description;
    public string PosterFallback => Media.Title.Length <= 18 ? Media.Title : Media.Title[..18];
    public Bitmap? PosterImage
    {
        get => _posterImage;
        private set => SetProperty(ref _posterImage, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public async Task LoadPosterAsync(CancellationToken cancellationToken)
    {
        PosterImage = await posterCacheService.LoadAsync(Media.PosterUrl, cancellationToken);
    }
}
