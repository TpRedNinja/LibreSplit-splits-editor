using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace LibreSplitEditor;

public partial class SplitsEditorWindow : Window
{
    // Grid columns that show game time (see SplitsEditorWindow.axaml).
    private static readonly int[] gameTimeColumns = { 3, 5, 7 };

    private static readonly FilePickerFileType splitFileType = new FilePickerFileType("Split files (JSON)")
    {
        Patterns = new[] { "*.json" }
    };

    private SplitFile currentFile = new SplitFile();
    private string? currentPath = null;

    // pathToOpen is the split file to load, or null to start with a new empty one.
    public SplitsEditorWindow(string? pathToOpen)
    {
        InitializeComponent();
        SetGameTimeColumnsVisible(false);

        if (pathToOpen == null)
        {
            ShowFile();
            SetStatus("New split file. Use \"Fill from speedrun.com…\" or type the game and category yourself.");
        }
        else
        {
            LoadFromPath(pathToOpen);
        }
    }

    private void LoadFromPath(string path)
    {
        try
        {
            currentFile = SplitFile.Load(path);
            currentPath = path;
            ShowFile();
            SetStatus("Opened " + path);
        }
        catch (Exception ex)
        {
            ShowFile();
            SetStatus("Could not open the file: " + ex.Message);
        }
    }

    // ---------- Moving data between the file and the controls ----------

    private void ShowFile()
    {
        NameBox.Text = currentFile.Name;
        CategoryBox.Text = currentFile.Category;
        AttemptsBox.Text = currentFile.AttemptCount;
        WorldRecordRealBox.Text = currentFile.WorldRecordReal;
        WorldRecordGameBox.Text = currentFile.WorldRecordGame;
        WorldRecordHolderBox.Text = currentFile.WorldRecordHolder;
        StartDelayBox.Text = currentFile.StartDelay;
        ComparisonBox.Text = currentFile.ComparisonMethod;
        WindowWidthBox.Text = currentFile.Width;
        WindowHeightBox.Text = currentFile.Height;
        ThemeBox.Text = currentFile.Theme;
        ThemeVariantBox.Text = currentFile.ThemeVariant;
        SplitGrid.ItemsSource = currentFile.Splits;

        string fileName = currentPath == null ? "new file" : Path.GetFileName(currentPath);
        Title = "LibreSplit Split Editor - " + fileName;
    }

    private void ReadForm()
    {
        SplitGrid.CommitEdit();

        currentFile.Name = NameBox.Text ?? "";
        currentFile.Category = CategoryBox.Text ?? "";
        currentFile.AttemptCount = AttemptsBox.Text ?? "";
        currentFile.WorldRecordReal = WorldRecordRealBox.Text ?? "";
        currentFile.WorldRecordGame = WorldRecordGameBox.Text ?? "";
        currentFile.WorldRecordHolder = WorldRecordHolderBox.Text ?? "";
        currentFile.StartDelay = StartDelayBox.Text ?? "";
        currentFile.ComparisonMethod = ComparisonBox.Text ?? "";
        currentFile.Width = WindowWidthBox.Text ?? "";
        currentFile.Height = WindowHeightBox.Text ?? "";
        currentFile.Theme = ThemeBox.Text ?? "";
        currentFile.ThemeVariant = ThemeVariantBox.Text ?? "";
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
    }

    private void SetGameTimeColumnsVisible(bool visible)
    {
        foreach (int index in gameTimeColumns)
        {
            SplitGrid.Columns[index].IsVisible = visible;
        }
    }

    private void GameTimeCheck_Changed(object? sender, RoutedEventArgs e)
    {
        SetGameTimeColumnsVisible(GameTimeCheck.IsChecked == true);
    }

    // ---------- File buttons ----------

    private void NewButton_Click(object? sender, RoutedEventArgs e)
    {
        currentFile = new SplitFile();
        currentPath = null;
        ShowFile();
        SetStatus("New split file.");
    }

    private async void OpenButton_Click(object? sender, RoutedEventArgs e)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Open split file",
            AllowMultiple = false,
            FileTypeFilter = new[] { splitFileType },
            SuggestedStartLocation = await GetStartFolderAsync()
        };

        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(options);
        if (files.Count == 0)
        {
            return;
        }

        LoadFromPath(files[0].Path.LocalPath);
    }

    private async void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        if (currentPath == null)
        {
            await SaveAsAsync();
        }
        else
        {
            TrySave(currentPath);
        }
    }

    private void HistoryButton_Click(object? sender, RoutedEventArgs e)
    {
        if (currentPath == null)
        {
            SetStatus("Save the splits file first, so the editor knows where its run history is.");
            return;
        }
        new RunHistoryWindow(currentPath).Show();
    }

    private async void SaveAsButton_Click(object? sender, RoutedEventArgs e)
    {
        await SaveAsAsync();
    }

    private async Task SaveAsAsync()
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save split file",
            SuggestedFileName = MakeFileName(),
            DefaultExtension = "json",
            FileTypeChoices = new[] { splitFileType },
            SuggestedStartLocation = await GetStartFolderAsync()
        };

        IStorageFile? file = await StorageProvider.SaveFilePickerAsync(options);
        if (file == null)
        {
            return;
        }
        TrySave(file.Path.LocalPath);
    }

    private void TrySave(string path)
    {
        try
        {
            ReadForm();
            currentFile.NormalizeTimes();
            currentFile.Save(path);
            currentPath = path;
            ShowFile();
            SetStatus("Saved " + path);
        }
        catch (Exception ex)
        {
            SetStatus("Could not save: " + ex.Message);
        }
    }

    private string MakeFileName()
    {
        string name = string.IsNullOrWhiteSpace(NameBox.Text) ? "splits" : NameBox.Text.Trim();
        char[] invalid = Path.GetInvalidFileNameChars();
        name = string.Concat(name.Select(letter => invalid.Contains(letter) ? '_' : letter));
        return name + ".json";
    }

    // LibreSplit keeps its split files in ~/.config/libresplit/splits by default.
    private async Task<IStorageFolder?> GetStartFolderAsync()
    {
        string? configFolder = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrEmpty(configFolder))
        {
            configFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        }

        string splitsFolder = Path.Combine(configFolder, "libresplit", "splits");
        if (!Directory.Exists(splitsFolder))
        {
            return null;
        }
        return await StorageProvider.TryGetFolderFromPathAsync(splitsFolder);
    }

    // ---------- speedrun.com ----------

    private async void SpeedrunButton_Click(object? sender, RoutedEventArgs e)
    {
        // Keep anything the user already typed, because ShowFile() redraws every field.
        ReadForm();

        SpeedrunWindow dialog = new SpeedrunWindow();
        SpeedrunResult? result = await dialog.ShowDialog<SpeedrunResult?>(this);
        if (result == null)
        {
            return;
        }

        currentFile.Name = result.Name;
        currentFile.Category = result.Category;
        if (result.WorldRecordReal != null || result.WorldRecordGame != null)
        {
            currentFile.WorldRecordReal = result.WorldRecordReal ?? "";
            currentFile.WorldRecordGame = result.WorldRecordGame ?? "";
            currentFile.WorldRecordHolder = result.WorldRecordHolder ?? "";
        }
        ShowFile();
        SetStatus("Filled in the game and category" + (result.WorldRecordReal != null || result.WorldRecordGame != null ? " and world record." : "."));
    }

    // ---------- Split list buttons ----------

    private void AddSplitButton_Click(object? sender, RoutedEventArgs e)
    {
        SplitGrid.CommitEdit();
        SplitRow row = new SplitRow { Title = "New split" };

        int index = SplitGrid.SelectedIndex;
        if (index >= 0)
        {
            currentFile.Splits.Insert(index + 1, row);
        }
        else
        {
            currentFile.Splits.Add(row);
        }
        SplitGrid.SelectedItem = row;
    }

    private void DuplicateSplitButton_Click(object? sender, RoutedEventArgs e)
    {
        SplitGrid.CommitEdit();
        if (SplitGrid.SelectedItem is not SplitRow original)
        {
            return;
        }

        SplitRow copy = new SplitRow
        {
            Title = original.Title,
            Icon = original.Icon,
            TimeReal = original.TimeReal,
            TimeGame = original.TimeGame,
            BestTimeReal = original.BestTimeReal,
            BestTimeGame = original.BestTimeGame,
            BestSegmentReal = original.BestSegmentReal,
            BestSegmentGame = original.BestSegmentGame,
            Raw = (System.Text.Json.Nodes.JsonObject?)original.Raw?.DeepClone()
        };
        currentFile.Splits.Insert(currentFile.Splits.IndexOf(original) + 1, copy);
        SplitGrid.SelectedItem = copy;
    }

    private void RemoveSplitButton_Click(object? sender, RoutedEventArgs e)
    {
        if (SplitGrid.SelectedItem is SplitRow row)
        {
            currentFile.Splits.Remove(row);
        }
    }

    private void MoveUpButton_Click(object? sender, RoutedEventArgs e)
    {
        MoveSelectedSplit(-1);
    }

    private void MoveDownButton_Click(object? sender, RoutedEventArgs e)
    {
        MoveSelectedSplit(1);
    }

    private void MoveSelectedSplit(int direction)
    {
        SplitGrid.CommitEdit();
        if (SplitGrid.SelectedItem is not SplitRow row)
        {
            return;
        }

        int oldIndex = currentFile.Splits.IndexOf(row);
        int newIndex = oldIndex + direction;
        if (newIndex < 0 || newIndex >= currentFile.Splits.Count)
        {
            return;
        }

        currentFile.Splits.Move(oldIndex, newIndex);
        SplitGrid.SelectedItem = row;
    }
}
