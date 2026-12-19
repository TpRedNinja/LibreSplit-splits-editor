using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace LibreSplitEditor;

public partial class ThemeEditorWindow : Window
{
    // One color picker per color in ThemeFile.ColorList, by color key.
    private readonly Dictionary<string, ColorPicker> colorPickers = new Dictionary<string, ColorPicker>();

    private ThemeFile currentFile = new ThemeFile();

    // pathToOpen is the theme .css file to load, or null to start a new theme.
    public ThemeEditorWindow(string? pathToOpen)
    {
        InitializeComponent();
        BuildColorPickers();

        if (pathToOpen == null)
        {
            ShowFile();
            SetStatus("New theme. Give it a name, pick colors, then Save.");
            return;
        }

        try
        {
            currentFile = ThemeFile.Load(pathToOpen);
            ReadNameFromPath(pathToOpen);
            ShowFile();
            SetStatus("Opened " + pathToOpen);
        }
        catch (Exception ex)
        {
            ShowFile();
            SetStatus("Could not open the theme: " + ex.Message);
        }
    }

    private void BuildColorPickers()
    {
        foreach (ThemeColorInfo info in ThemeFile.ColorList)
        {
            ColorPicker picker = new ColorPicker();
            picker.Color = Color.Parse(info.DefaultHex);
            colorPickers[info.Key] = picker;

            StackPanel row = new StackPanel();
            row.Orientation = Avalonia.Layout.Orientation.Horizontal;
            row.Spacing = 10;
            row.Children.Add(picker);
            row.Children.Add(new TextBlock { Text = info.Label, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
            ColorPanel.Children.Add(row);
        }
    }

    // A theme file is themes/<name>/<name>.css or themes/<name>/<name>-<variant>.css.
    private void ReadNameFromPath(string path)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        string folderName = Path.GetFileName(Path.GetDirectoryName(path) ?? "");

        if (fileName.StartsWith(folderName + "-"))
        {
            NameBox.Text = folderName;
            VariantBox.Text = fileName.Substring(folderName.Length + 1);
        }
        else
        {
            NameBox.Text = fileName;
            VariantBox.Text = "";
        }
    }

    private void ShowFile()
    {
        CssBox.Text = currentFile.Css;
        UseColorsCheck.IsChecked = currentFile.UseColors;

        foreach (ThemeColorInfo info in ThemeFile.ColorList)
        {
            colorPickers[info.Key].Color = Color.Parse(currentFile.Colors[info.Key]);
        }
    }

    private void ReadForm()
    {
        currentFile.Css = CssBox.Text ?? "";
        currentFile.UseColors = UseColorsCheck.IsChecked == true;

        foreach (ThemeColorInfo info in ThemeFile.ColorList)
        {
            Color color = colorPickers[info.Key].Color;
            currentFile.Colors[info.Key] = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
    }

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        string name = NameBox.Text?.Trim() ?? "";
        string variant = VariantBox.Text?.Trim() ?? "";

        if (name.Length == 0)
        {
            SetStatus("Type a theme name first.");
            return;
        }
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || variant.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            SetStatus("The name and variant cannot contain characters like / or *.");
            return;
        }

        // LibreSplit looks for themes/<name>/<name>.css and themes/<name>/<name>-<variant>.css.
        string fileName = variant.Length == 0 ? name + ".css" : name + "-" + variant + ".css";
        string path = Path.Combine(ConfigFolders.Themes, name, fileName);

        try
        {
            ReadForm();
            currentFile.Save(path);
            PathText.Text = path;
            SetStatus("Saved " + path + ". In LibreSplit, set Theme name to \"" + name + "\"" + (variant.Length == 0 ? "." : " and Theme Variant to \"" + variant + "\"."));
        }
        catch (Exception ex)
        {
            SetStatus("Could not save: " + ex.Message);
        }
    }
}
