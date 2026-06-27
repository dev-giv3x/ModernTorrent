using Avalonia.Controls;
using Avalonia.Input;
using ModernTorrent.App.ViewModels;

namespace ModernTorrent.App.Views;

public sealed partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
        
        DataContextChanged += async (sender, args) =>
        {
            if (DataContext is SearchViewModel viewModel)
            {
                System.Console.WriteLine("[DEBUG] ViewModel подцепилась! Запускаем InitializeAsync...");
                await viewModel.InitializeAsync();
            }
        };
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not SearchViewModel viewModel)
            return;

        if (viewModel.SearchCommand.CanExecute(null))
            viewModel.SearchCommand.Execute(null);
    }
}
