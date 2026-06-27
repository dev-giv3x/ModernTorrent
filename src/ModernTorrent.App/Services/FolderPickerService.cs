using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace ModernTorrent.App.Services;

public sealed class FolderPickerService
{
    public TopLevel? TopLevel { get; set; }

    public async Task<string?> PickFolderAsync(string currentPath)
    {
        if (TopLevel is null || !TopLevel.StorageProvider.CanOpen)
            return null;

        IStorageFolder? startLocation = null;
        if (Directory.Exists(currentPath))
            startLocation = await TopLevel.StorageProvider.TryGetFolderFromPathAsync(currentPath);

        var folders = await TopLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Выберите папку для загрузок",
            AllowMultiple = false,
            SuggestedStartLocation = startLocation
        });

        return folders.FirstOrDefault()?.TryGetLocalPath();
    }
}
