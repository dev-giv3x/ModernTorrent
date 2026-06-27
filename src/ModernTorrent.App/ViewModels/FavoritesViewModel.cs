using System.Collections.ObjectModel;
using ModernTorrent.App.Mvvm;
using ModernTorrent.Core.Services;

namespace ModernTorrent.App.ViewModels;

public sealed class FavoritesViewModel : ViewModelBase
{
    private readonly IFavoritesRepository _favoritesRepository;

    public FavoritesViewModel(IFavoritesRepository favoritesRepository)
    {
        _favoritesRepository = favoritesRepository;
        RefreshCommand = new AsyncRelayCommand(_ => LoadAsync());
        RemoveCommand = new AsyncRelayCommand(RemoveAsync, parameter => parameter is FavoriteItemViewModel);
    }

    public ObservableCollection<FavoriteItemViewModel> Favorites { get; } = [];
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand RemoveCommand { get; }

    public async Task LoadAsync()
    {
        var items = await _favoritesRepository.GetAsync(CancellationToken.None);
        Favorites.Clear();
        foreach (var item in items)
            Favorites.Add(new FavoriteItemViewModel(item));
    }

    private async Task RemoveAsync(object? parameter)
    {
        if (parameter is not FavoriteItemViewModel favorite)
            return;

        await _favoritesRepository.RemoveAsync(favorite.MediaId, CancellationToken.None);
        Favorites.Remove(favorite);
    }
}
