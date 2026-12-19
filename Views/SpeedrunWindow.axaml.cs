using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LibreSplitEditor;

public partial class SpeedrunWindow : Window
{
    // One drop-down per subcategory variable of the chosen category.
    private readonly List<(SrcVariable Variable, ComboBox Box)> variableBoxes = new List<(SrcVariable, ComboBox)>();

    // Used to wait a moment after typing, and to drop a search when the text has changed again.
    private CancellationTokenSource? searchDelay;

    public SpeedrunWindow()
    {
        InitializeComponent();

        // Search while typing: every change to the text restarts a short timer.
        SearchBox.PropertyChanged += (sender, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                SearchWhileTyping();
            }
        };
    }

    private async void SearchWhileTyping()
    {
        searchDelay?.Cancel();
        searchDelay = new CancellationTokenSource();
        CancellationToken token = searchDelay.Token;

        string text = SearchBox.Text?.Trim() ?? "";
        if (text.Length < 2)
        {
            return;
        }

        try
        {
            await Task.Delay(400, token);
            await RunSearchAsync(text, token);
        }
        catch (OperationCanceledException)
        {
            // The text changed again, so a newer search replaces this one.
        }
    }

    private async Task RunSearchAsync(string text, CancellationToken token)
    {
        try
        {
            StatusText.Text = "Searching…";
            List<SrcGame> games = await SpeedrunApi.SearchGamesAsync(text, token);
            GameList.ItemsSource = games;
            StatusText.Text = games.Count == 0 ? "No games found." : "";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Search failed: " + ex.Message;
        }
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
        searchDelay?.Cancel();
        searchDelay = new CancellationTokenSource();

        string text = SearchBox.Text?.Trim() ?? "";
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            await RunSearchAsync(text, searchDelay.Token);
        }
        catch (OperationCanceledException)
        {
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

        // The category line is the category plus its subcategories and variables.
        // A value that repeats one already there (PC and PC) is only shown once.
        List<string> categoryParts = new List<string> { category.Name };
        Dictionary<string, string> choices = new Dictionary<string, string>();
        foreach ((SrcVariable variable, ComboBox box) in variableBoxes)
        {
            if (box.SelectedItem is SrcValue value)
            {
                bool alreadyThere = categoryParts.Any(part => part.Equals(value.Label, StringComparison.OrdinalIgnoreCase));
                if (!alreadyThere)
                {
                    categoryParts.Add(value.Label);
                }
                choices[variable.Id] = value.Id;
            }
        }

        string? worldRecordReal = null;
        string? worldRecordGame = null;
        string? worldRecordHolder = null;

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
                    worldRecordHolder = found.Value.Holder;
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

        Close(new SpeedrunResult(game.Name, string.Join(" - ", categoryParts), worldRecordReal, worldRecordGame, worldRecordHolder));
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Close(null);
    }
}
