using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LibreSplitEditor;

// One history file (one day) and the attempts inside it.
public class HistoryFile
{
    public string FilePath { get; set; } = "";
    public JsonArray Attempts { get; set; } = new JsonArray();

    // True when attempts were removed and the file has not been saved yet.
    public bool Changed { get; set; } = false;
}

// One attempt (one line in the grid).
public class RunAttempt
{
    public HistoryFile Source { get; }

    // The original JSON of this attempt, so the file can be written back without losing anything.
    public JsonObject Node { get; }

    public string Date { get; }
    public string Start { get; }
    public string Reason { get; }
    public string FinalReal { get; }
    public string FinalGame { get; }
    public int SplitsReached { get; }

    public RunAttempt(HistoryFile source, JsonObject node)
    {
        Source = source;
        Node = node;
        Date = Path.GetFileNameWithoutExtension(source.FilePath);
        Start = ReadText(node["start_time"]);
        Reason = ReadText(node["reason"]);

        JsonObject? finalTime = node["final_time"] as JsonObject;
        FinalReal = finalTime == null ? "" : ReadText(finalTime["real_time"]);
        FinalGame = finalTime == null ? "" : ReadText(finalTime["game_time"]);

        int reached = 0;
        if (node["splits"] is JsonArray splits)
        {
            foreach (JsonNode? split in splits)
            {
                if (split is JsonObject splitObject && splitObject["time"] is JsonObject)
                {
                    reached++;
                }
            }
        }
        SplitsReached = reached;
    }

    private static string ReadText(JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out string? text))
        {
            return text ?? "";
        }
        return "";
    }
}

// The run history LibreSplit keeps for one splits file: one JSON file per day,
// each holding an array of attempts.
public class RunHistory
{
    public List<string> Folders { get; } = new List<string>();
    public List<HistoryFile> Files { get; } = new List<HistoryFile>();
    public List<RunAttempt> Attempts { get; } = new List<RunAttempt>();

    // How many history files could not be read (broken JSON, not an array).
    public int SkippedFiles { get; private set; } = 0;

    public bool HasChanges => Files.Any(file => file.Changed);

    // LibreSplit puts the history in a folder named like the splits file (without .json),
    // either next to the splits file or in ~/.config/libresplit/runs. Returns the ones that exist.
    public static List<string> FindFolders(string splitsPath)
    {
        List<string> folders = new List<string>();
        string name = Path.GetFileNameWithoutExtension(splitsPath);

        string? directory = Path.GetDirectoryName(splitsPath);
        if (!string.IsNullOrEmpty(directory))
        {
            string nextToSplits = Path.Combine(directory, name);
            if (Directory.Exists(nextToSplits))
            {
                folders.Add(nextToSplits);
            }
        }

        string inConfig = Path.Combine(ConfigFolders.Root, "runs", name);
        if (Directory.Exists(inConfig) && !folders.Contains(inConfig))
        {
            folders.Add(inConfig);
        }

        return folders;
    }

    public static RunHistory Load(string splitsPath)
    {
        JsonDocumentOptions options = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        RunHistory history = new RunHistory();
        history.Folders.AddRange(FindFolders(splitsPath));

        foreach (string folder in history.Folders)
        {
            string[] paths = Directory.GetFiles(folder, "*.json");
            Array.Sort(paths, StringComparer.Ordinal);

            foreach (string path in paths)
            {
                JsonArray? array = null;
                try
                {
                    array = JsonNode.Parse(File.ReadAllText(path), null, options) as JsonArray;
                }
                catch (Exception)
                {
                    array = null;
                }

                if (array == null)
                {
                    history.SkippedFiles++;
                    continue;
                }

                HistoryFile file = new HistoryFile { FilePath = path, Attempts = array };
                history.Files.Add(file);

                foreach (JsonNode? item in array)
                {
                    if (item is JsonObject attempt)
                    {
                        history.Attempts.Add(new RunAttempt(file, attempt));
                    }
                }
            }
        }

        return history;
    }

    // Takes the attempt out of its file. Nothing is written until Save is called.
    public void Remove(RunAttempt attempt)
    {
        attempt.Source.Attempts.Remove(attempt.Node);
        attempt.Source.Changed = true;
        Attempts.Remove(attempt);
    }

    // Writes every changed file. The old file is kept next to it with .bak added.
    // Returns how many files were written.
    public int Save()
    {
        JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        int written = 0;
        foreach (HistoryFile file in Files)
        {
            if (!file.Changed)
            {
                continue;
            }

            string text = file.Attempts.ToJsonString(options) + "\n";
            File.Copy(file.FilePath, file.FilePath + ".bak", true);

            // Write to a temporary file first so a crash can never leave half a history file.
            string temporary = file.FilePath + ".tmp";
            File.WriteAllText(temporary, text);
            File.Move(temporary, file.FilePath, true);

            file.Changed = false;
            written++;
        }
        return written;
    }
}
