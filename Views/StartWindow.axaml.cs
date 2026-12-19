using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace LibreSplitEditor;

// The first window: pick what kind of file to edit, then pick the file.
public partial class StartWindow : Window
{
    private static readonly FilePickerFileType jsonFileType = new FilePickerFileType("JSON files")
    {
        Patterns = new[] { "*.json" }
    };

    private static readonly FilePickerFileType cssFileType = new FilePickerFileType("Theme files (CSS)")
    {
        Patterns = new[] { "*.css" }
    };

    public StartWindow()
    {
        InitializeComponent();
    }

    // Shows the file picker in the right LibreSplit folder. Returns the chosen path, or null.
    private async Task<string?> PickFileAsync(string title, string folder, FilePickerFileType fileType)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[] { fileType },
            SuggestedStartLocation = await ConfigFolders.GetStartFolderAsync(StorageProvider, folder)
        };

        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(options);
        if (files.Count == 0)
        {
            return null;
        }
        return files[0].Path.LocalPath;
    }

    // ---------- Splits ----------

    private void NewSplitsButton_Click(object? sender, RoutedEventArgs e)
    {
        new SplitsEditorWindow(null).Show();
    }

    private async void OpenSplitsButton_Click(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFileAsync("Open split file", ConfigFolders.Splits, jsonFileType);
        if (path != null)
        {
            new SplitsEditorWindow(path).Show();
        }
    }

    // ---------- Theme ----------

    private void NewThemeButton_Click(object? sender, RoutedEventArgs e)
    {
        new ThemeEditorWindow(null).Show();
    }

    private async void OpenThemeButton_Click(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFileAsync("Open theme", ConfigFolders.Themes, cssFileType);
        if (path != null)
        {
            new ThemeEditorWindow(path).Show();
        }
    }

    // ---------- Layout ----------

    private void NewLayoutButton_Click(object? sender, RoutedEventArgs e)
    {
        new LayoutEditorWindow(null).Show();
    }

    private async void OpenLayoutButton_Click(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFileAsync("Open layout", ConfigFolders.Layouts, jsonFileType);
        if (path != null)
        {
            new LayoutEditorWindow(path).Show();
        }
    }
}
