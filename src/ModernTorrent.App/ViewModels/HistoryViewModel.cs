using System.Collections.ObjectModel;
using ModernTorrent.App.Mvvm;
using ModernTorrent.Core.Services;

namespace ModernTorrent.App.ViewModels;

public sealed class HistoryViewModel : ViewModelBase
{
    private readonly IHistoryRepository _historyRepository;

    public HistoryViewModel(IHistoryRepository historyRepository)
    {
        _historyRepository = historyRepository;
        RefreshCommand = new AsyncRelayCommand(_ => LoadAsync());
        ClearCommand = new AsyncRelayCommand(_ => ClearAsync());
    }

    public ObservableCollection<HistoryItemViewModel> History { get; } = [];
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ClearCommand { get; }

    public async Task LoadAsync()
    {
        var items = await _historyRepository.GetAsync(CancellationToken.None);
        History.Clear();
        foreach (var item in items)
            History.Add(new HistoryItemViewModel(item));
    }

    private async Task ClearAsync()
    {
        await _historyRepository.ClearAsync(CancellationToken.None);
        History.Clear();
    }
}
