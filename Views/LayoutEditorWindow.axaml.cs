using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace LibreSplitEditor;

public partial class LayoutEditorWindow : Window
{
    // The components LibreSplit knows about (see src/gui/component/components.c in LibreSplit).
    // If you add a new component to LibreSplit, add its name here too.
    private static readonly string[] knownComponents =
    {
        "title", "splits", "timer", "detailed-timer", "prev-segment", "best-sum", "run-predict", "pb", "wr", "current-comparison"
    };

    private static readonly FilePickerFileType layoutFileType = new FilePickerFileType("Layout files (JSON)")
    {
        Patterns = new[] { "*.json" }
    };

    private LayoutFile currentFile = new LayoutFile();
    private string? currentPath = null;

    // pathToOpen is the layout file to load, or null to start a new layout.
    public LayoutEditorWindow(string? pathToOpen)
    {
        InitializeComponent();
        NewComponentBox.ItemsSource = knownComponents;
        NewComponentBox.SelectedIndex = 0;

        if (pathToOpen == null)
        {
            ShowFile();
            SetStatus("New layout. Add components, then Save.");
            return;
        }

        try
        {
            currentFile = LayoutFile.Load(pathToOpen);
            currentPath = pathToOpen;
            ShowFile();
            SetStatus("Opened " + pathToOpen);
        }
        catch (Exception ex)
        {
            ShowFile();
            SetStatus("Could not open the layout: " + ex.Message);
        }
    }

    private void ShowFile()
    {
        ComponentGrid.ItemsSource = currentFile.Components;
        SettingsGrid.ItemsSource = null;
        SettingsHeader.Text = "Settings";

        string fileName = currentPath == null ? "new layout" : Path.GetFileName(currentPath);
        Title = "LibreSplit Layout Editor - " + fileName;
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
    }

    // ---------- Components ----------

    private void ComponentGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ComponentGrid.SelectedItem is LayoutComponent component)
        {
            SettingsGrid.ItemsSource = component.Settings;
            SettingsHeader.Text = "Settings of \"" + component.Name + "\"";
        }
        else
        {
            SettingsGrid.ItemsSource = null;
            SettingsHeader.Text = "Settings";
        }
    }

    private void AddComponentButton_Click(object? sender, RoutedEventArgs e)
    {
        string? name = NewComponentBox.SelectedItem as string;
        if (name == null)
        {
            return;
        }

        LayoutComponent component = new LayoutComponent { Name = name, Enabled = true };

        int index = ComponentGrid.SelectedIndex;
        if (index >= 0)
        {
            currentFile.Components.Insert(index + 1, component);
        }
        else
        {
            currentFile.Components.Add(component);
        }
        ComponentGrid.SelectedItem = component;
    }

    private void RemoveComponentButton_Click(object? sender, RoutedEventArgs e)
    {
        if (ComponentGrid.SelectedItem is LayoutComponent component)
        {
            currentFile.Components.Remove(component);
        }
    }

    private void MoveUpButton_Click(object? sender, RoutedEventArgs e)
    {
        MoveSelectedComponent(-1);
    }

    private void MoveDownButton_Click(object? sender, RoutedEventArgs e)
    {
        MoveSelectedComponent(1);
    }

    private void MoveSelectedComponent(int direction)
    {
        ComponentGrid.CommitEdit();
        if (ComponentGrid.SelectedItem is not LayoutComponent component)
        {
            return;
        }

        int oldIndex = currentFile.Components.IndexOf(component);
        int newIndex = oldIndex + direction;
        if (newIndex < 0 || newIndex >= currentFile.Components.Count)
        {
            return;
        }

        // Remove and insert again: the grid does not always redraw after a Move.
        currentFile.Components.RemoveAt(oldIndex);
        currentFile.Components.Insert(newIndex, component);
        ComponentGrid.SelectedItem = component;
        ComponentGrid.ScrollIntoView(component, null);
    }

    // ---------- Settings ----------

    private void AddSettingButton_Click(object? sender, RoutedEventArgs e)
    {
        if (ComponentGrid.SelectedItem is not LayoutComponent component)
        {
            SetStatus("Select a component first.");
            return;
        }

        LayoutSetting setting = new LayoutSetting { Key = "new_setting", Value = "true" };
        component.Settings.Add(setting);
        SettingsGrid.SelectedItem = setting;
    }

    private void RemoveSettingButton_Click(object? sender, RoutedEventArgs e)
    {
        if (ComponentGrid.SelectedItem is LayoutComponent component
            && SettingsGrid.SelectedItem is LayoutSetting setting)
        {
            component.Settings.Remove(setting);
        }
    }

    // ---------- Saving ----------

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

    private async void SaveAsButton_Click(object? sender, RoutedEventArgs e)
    {
        await SaveAsAsync();
    }

    private async Task SaveAsAsync()
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save layout",
            SuggestedFileName = currentPath == null ? "layout.json" : Path.GetFileName(currentPath),
            DefaultExtension = "json",
            FileTypeChoices = new[] { layoutFileType },
            SuggestedStartLocation = await ConfigFolders.GetStartFolderAsync(StorageProvider, ConfigFolders.Layouts)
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
            ComponentGrid.CommitEdit();
            SettingsGrid.CommitEdit();
            currentFile.Save(path);
            currentPath = path;
            Title = "LibreSplit Layout Editor - " + Path.GetFileName(path);
            SetStatus("Saved " + path + ". Set it in a split file with the \"layout\" key to use it.");
        }
        catch (Exception ex)
        {
            SetStatus("Could not save: " + ex.Message);
        }
    }
}
