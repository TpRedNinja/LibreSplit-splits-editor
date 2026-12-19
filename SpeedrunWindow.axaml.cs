using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LibreSplitEditor;

public partial class SpeedrunWindow : Window
{
    // One drop-down per subcategory variable of the chosen category.
    private readonly List<(SrcVariable Variable, ComboBox Box)> variableBoxes = new List<(SrcVariable, ComboBox)>();

    public SpeedrunWindow()
    {
        InitializeComponent();
    }

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SearchButton_Click(sender, e);
        }
    }

    private async void SearchButton_Click(object? sender, RoutedEventArgs e)
    {
        string text = SearchBox.Text?.Trim() ?? "";
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            StatusText.Text = "Searching…";
            GameList.ItemsSource = await SpeedrunApi.SearchGamesAsync(text);
            StatusText.Text = "";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Search failed: " + ex.Message;
        }
    }

    private void GameList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        SrcGame? game = GameList.SelectedItem as SrcGame;
        CategoryBox.ItemsSource = game?.Categories;
        CategoryBox.SelectedIndex = (game != null && game.Categories.Count > 0) ? 0 : -1;
    }

    private void CategoryBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        VariablePanel.Children.Clear();
        variableBoxes.Clear();

        SrcCategory? category = CategoryBox.SelectedItem as SrcCategory;
        if (category == null)
        {
            return;
        }

        foreach (SrcVariable variable in category.Variables)
        {
            ComboBox box = new ComboBox();
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            box.ItemsSource = variable.Values;

            SrcValue? defaultValue = variable.Values.Find(value => value.Id == variable.DefaultValueId);
            box.SelectedItem = defaultValue ?? (variable.Values.Count > 0 ? variable.Values[0] : null);

            StackPanel row = new StackPanel();
            row.Spacing = 4;
            row.Children.Add(new TextBlock { Text = variable.Name, FontWeight = Avalonia.Media.FontWeight.SemiBold });
            row.Children.Add(box);
            VariablePanel.Children.Add(row);

            variableBoxes.Add((variable, box));
        }
    }

    private async void ApplyButton_Click(object? sender, RoutedEventArgs e)
    {
        SrcGame? game = GameList.SelectedItem as SrcGame;
        SrcCategory? category = CategoryBox.SelectedItem as SrcCategory;
        if (game == null || category == null)
        {
            StatusText.Text = "Pick a game and a category first.";
            return;
        }

        string title = game.Name + " - " + category.Name;
        Dictionary<string, string> choices = new Dictionary<string, string>();
        foreach ((SrcVariable variable, ComboBox box) in variableBoxes)
        {
            if (box.SelectedItem is SrcValue value)
            {
                title += " - " + value.Label;
                choices[variable.Id] = value.Id;
            }
        }

        string? worldRecordReal = null;
        string? worldRecordGame = null;

        if (WorldRecordCheck.IsChecked == true)
        {
            try
            {
                ApplyButton.IsEnabled = false;
                StatusText.Text = "Looking up the world record…";
                var found = await SpeedrunApi.GetWorldRecordAsync(game.Id, category.Id, choices);
                if (found != null)
                {
                    worldRecordReal = found.Value.Real;
                    worldRecordGame = found.Value.Game;
                }
            }
            catch (Exception ex)
            {
                // The title is still useful, so carry on without a world record.
                StatusText.Text = "Could not fetch the world record: " + ex.Message;
            }
            finally
            {
                ApplyButton.IsEnabled = true;
            }
        }

        Close(new SpeedrunResult(title, worldRecordReal, worldRecordGame));
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Close(null);
    }
}
