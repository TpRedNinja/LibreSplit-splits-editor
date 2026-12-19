using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LibreSplitEditor;

// A LibreSplit split file. Everything the editor shows is stored as text here.
// The original JSON is kept in Root so unknown keys are written back untouched.
public class SplitFile
{
    public JsonObject Root { get; private set; } = new JsonObject();

    // LibreSplit reads the game from "name" and the category line from "category".
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string AttemptCount { get; set; } = "0";
    public string StartDelay { get; set; } = "";
    public string WorldRecordReal { get; set; } = "";
    public string WorldRecordGame { get; set; } = "";
    public string WorldRecordHolder { get; set; } = "";
    public string ComparisonMethod { get; set; } = "";
    public string Width { get; set; } = "";
    public string Height { get; set; } = "";
    public string Theme { get; set; } = "";
    public string ThemeVariant { get; set; } = "";

    public ObservableCollection<SplitRow> Splits { get; set; } = new ObservableCollection<SplitRow>();

    // ---------- Loading ----------

    public static SplitFile Load(string path)
    {
        JsonDocumentOptions options = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        JsonNode? node = JsonNode.Parse(File.ReadAllText(path), null, options);
        if (node is not JsonObject root)
        {
            throw new FormatException("The file is not a JSON object.");
        }

        SplitFile file = new SplitFile();
        file.Root = root;
        // Older files (and files made by earlier versions of this editor) only have "title".
        file.Name = ReadText(root["name"]);
        if (file.Name.Length == 0)
        {
            file.Name = ReadText(root["title"]);
        }
        file.Category = ReadText(root["category"]);
        file.AttemptCount = ReadText(root["attempt_count"]);
        file.StartDelay = ReadText(root["start_delay"]);
        ReadTime(root["world_record"], out string worldRecordReal, out string worldRecordGame);
        file.WorldRecordReal = worldRecordReal;
        file.WorldRecordGame = worldRecordGame;
        file.WorldRecordHolder = ReadText(root["world_record_holder"]);
        file.ComparisonMethod = ReadText(root["comparison_method"]);
        file.Width = ReadText(root["width"]);
        file.Height = ReadText(root["height"]);
        file.Theme = ReadText(root["theme"]);
        file.ThemeVariant = ReadText(root["theme_variant"]);

        if (root["splits"] is JsonArray splitArray)
        {
            foreach (JsonNode? splitNode in splitArray)
            {
                if (splitNode is not JsonObject splitObject)
                {
                    continue;
                }

                SplitRow row = new SplitRow();
                row.Raw = splitObject;
                row.Title = ReadText(splitObject["title"]);
                row.Icon = ReadText(splitObject["icon"]);
                ReadTime(splitObject["time"], out string timeReal, out string timeGame);
                ReadTime(splitObject["best_time"], out string bestTimeReal, out string bestTimeGame);
                ReadTime(splitObject["best_segment"], out string bestSegmentReal, out string bestSegmentGame);
                row.TimeReal = timeReal;
                row.TimeGame = timeGame;
                row.BestTimeReal = bestTimeReal;
                row.BestTimeGame = bestTimeGame;
                row.BestSegmentReal = bestSegmentReal;
                row.BestSegmentGame = bestSegmentGame;
                file.Splits.Add(row);
            }
        }

        return file;
    }

    private static string ReadText(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<string>(out string? text))
            {
                return text ?? "";
            }
            return value.ToJsonString();
        }
        return "";
    }

    // A time in a split file is an object like { "real_time": "...", "game_time": "..." }.
    // A plain string is accepted too and treated as the real time.
    private static void ReadTime(JsonNode? node, out string realTime, out string gameTime)
    {
        realTime = "";
        gameTime = "";

        if (node is JsonObject timeObject)
        {
            realTime = ReadText(timeObject["real_time"]);
            gameTime = ReadText(timeObject["game_time"]);
        }
        else if (node is JsonValue)
        {
            realTime = ReadText(node);
        }
    }

    // ---------- Checking times ----------

    // Rewrites every time into HH:MM:SS.mmmmmm. Throws if a time is not valid.
    public void NormalizeTimes()
    {
        StartDelay = FixTime(StartDelay, "Start delay");
        WorldRecordReal = FixTime(WorldRecordReal, "World record (real time)");
        WorldRecordGame = FixTime(WorldRecordGame, "World record (game time)");

        int number = 0;
        foreach (SplitRow row in Splits)
        {
            number++;
            string where = $"Split {number} ({row.Title})";
            row.TimeReal = FixTime(row.TimeReal, where + " time");
            row.TimeGame = FixTime(row.TimeGame, where + " game time");
            row.BestTimeReal = FixTime(row.BestTimeReal, where + " best time");
            row.BestTimeGame = FixTime(row.BestTimeGame, where + " best game time");
            row.BestSegmentReal = FixTime(row.BestSegmentReal, where + " best segment");
            row.BestSegmentGame = FixTime(row.BestSegmentGame, where + " best game segment");
        }
    }

    private static string FixTime(string text, string where)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        string? fixedText = TimeFormat.Normalize(text);
        if (fixedText == null)
        {
            throw new FormatException($"{where}: \"{text}\" is not a valid time. Try 1:23.456 or 01:02:03.123456.");
        }
        return fixedText;
    }

    // ---------- Saving ----------

    public void Save(string path)
    {
        JsonObject root = (JsonObject)Root.DeepClone();

        SetText(root, "name", Name);
        SetText(root, "category", Category);
        root.Remove("title"); // "name" replaces it
        SetNumber(root, "attempt_count", AttemptCount);
        SetText(root, "start_delay", StartDelay);
        WriteTime(root, "world_record", WorldRecordReal, WorldRecordGame);
        SetText(root, "world_record_holder", WorldRecordHolder);
        SetNumber(root, "comparison_method", ComparisonMethod);
        SetNumber(root, "width", Width);
        SetNumber(root, "height", Height);
        SetText(root, "theme", Theme);
        SetText(root, "theme_variant", ThemeVariant);

        JsonArray splitArray = new JsonArray();
        foreach (SplitRow row in Splits)
        {
            JsonObject splitObject = row.Raw != null ? (JsonObject)row.Raw.DeepClone() : new JsonObject();
            splitObject["title"] = row.Title;
            SetText(splitObject, "icon", row.Icon);
            WriteTime(splitObject, "time", row.TimeReal, row.TimeGame);
            WriteTime(splitObject, "best_time", row.BestTimeReal, row.BestTimeGame);
            WriteTime(splitObject, "best_segment", row.BestSegmentReal, row.BestSegmentGame);
            splitArray.Add(splitObject);
        }
        root["splits"] = splitArray;

        JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        string? folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }
        File.WriteAllText(path, root.ToJsonString(options) + "\n");

        // Remember what was written so the next save starts from it.
        Root = root;
    }

    private static void SetText(JsonObject target, string key, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            target.Remove(key);
        }
        else
        {
            target[key] = text;
        }
    }

    private static void SetNumber(JsonObject target, string key, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            target.Remove(key);
            return;
        }

        if (!int.TryParse(text.Trim(), out int number))
        {
            throw new FormatException($"\"{key}\" must be a whole number, but it is \"{text}\".");
        }
        target[key] = number;
    }

    private static void WriteTime(JsonObject target, string key, string realTime, string gameTime)
    {
        if (string.IsNullOrWhiteSpace(realTime) && string.IsNullOrWhiteSpace(gameTime))
        {
            target.Remove(key);
            return;
        }

        JsonObject? timeObject = target[key] as JsonObject;
        if (timeObject == null)
        {
            timeObject = new JsonObject();
            target[key] = timeObject;
        }

        SetText(timeObject, "real_time", realTime);
        SetText(timeObject, "game_time", gameTime);
    }
}
