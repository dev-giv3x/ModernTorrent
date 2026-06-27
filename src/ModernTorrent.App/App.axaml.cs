using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ModernTorrent.App.Composition;
using ModernTorrent.App.Views;

namespace ModernTorrent.App;

public sealed partial class App : Application
{
    private AppComposition? _composition;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _composition = AppComposition.Build();
            var window = new MainWindow
            {
                DataContext = _composition.MainWindowViewModel
            };

            _composition.FolderPickerService.TopLevel = window;
            desktop.MainWindow = window;
            desktop.Exit += (_, _) => _composition.Dispose();
            _ = _composition.MainWindowViewModel.InitializeAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
