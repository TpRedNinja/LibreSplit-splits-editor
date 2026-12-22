using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LibreSplitEditor;

// Shows every recorded attempt of a splits file so bad ones (test runs, accidental starts)
// can be removed. LibreSplit uses this history for the Average comparison.
public partial class RunHistoryWindow : Window
{
    private readonly RunHistory history;
    private readonly ObservableCollection<RunAttempt> rows = new ObservableCollection<RunAttempt>();

    // splitsPath is the splits file whose history should be shown.
    public RunHistoryWindow(string splitsPath)
    {
        InitializeComponent();
        history = RunHistory.Load(splitsPath);
        Title = "LibreSplit Run History - " + Path.GetFileName(splitsPath);

        // Newest attempts first.
        IEnumerable<RunAttempt> sorted = history.Attempts
            .OrderByDescending(attempt => attempt.Start, StringComparer.Ordinal)
            .ThenByDescending(attempt => attempt.Date, StringComparer.Ordinal);
        foreach (RunAttempt attempt in sorted)
        {
            rows.Add(attempt);
        }
        HistoryGrid.ItemsSource = rows;

        if (history.Folders.Count == 0)
        {
            InfoText.Text = "No run history was found for this splits file. LibreSplit keeps it in a folder "
                + "named like the splits file, either next to it or in ~/.config/libresplit/runs.";
        }
        else
        {
            string text = "History folder: " + string.Join(", ", history.Folders) + ". Attempts: " + rows.Count + ".";
            if (history.SkippedFiles > 0)
            {
                text += " " + history.SkippedFiles + " file(s) could not be read and were left alone.";
            }
            InfoText.Text = text;
        }
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
    }

    private void RemoveButton_Click(object? sender, RoutedEventArgs e)
    {
        List<RunAttempt> selected = HistoryGrid.SelectedItems.OfType<RunAttempt>().ToList();
        if (selected.Count == 0)
        {
            SetStatus("Select one or more attempts first.");
            return;
        }

        foreach (RunAttempt attempt in selected)
        {
            history.Remove(attempt);
            rows.Remove(attempt);
        }
        SetStatus("Removed " + selected.Count + " attempt(s) from the list. Click Save to write the change.");
    }

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        if (!history.HasChanges)
        {
            SetStatus("Nothing to save.");
            return;
        }

        try
        {
            int written = history.Save();
            SetStatus("Saved " + written + " file(s). The old version of each is kept as .json.bak. "
                + "Restart LibreSplit (or finish a run and save) so the Average comparison picks up the change.");
        }
        catch (Exception ex)
        {
            SetStatus("Could not save: " + ex.Message);
        }
    }
}
