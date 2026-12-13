using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using HoverSheet.ViewModels;

namespace HoverSheet;

public partial class SettingsWindow : Window
{
    public SettingsWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private async void BrowseButton_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "フォルダを選択",
            AllowMultiple = false
        });

        if (folders.Count >= 1)
        {
            var folder = folders[0];
            var folderPath = folder.TryGetLocalPath();

            if (DataContext is MainWindowViewModel vm && folderPath != null)
            {
                vm.FolderPath = folderPath;
            }
        }
        
    }
}