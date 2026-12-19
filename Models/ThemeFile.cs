using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LibreSplitEditor;

// One color the theme editor lets you pick.
public class ThemeColorInfo
{
    public string Key { get; }
    public string Label { get; }
    public string DefaultHex { get; }

    public ThemeColorInfo(string key, string label, string defaultHex)
    {
        Key = key;
        Label = label;
        DefaultHex = defaultHex;
    }
}

// A LibreSplit theme (.css). The colors picked in the editor are written as one block at the
// end of the file. Everything outside that block is kept exactly as typed.
public class ThemeFile
{
    private const string StartMarker = "/* ===== LibreSplit Editor colors: start (the editor rewrites this block) ===== */";
    private const string EndMarker = "/* ===== LibreSplit Editor colors: end ===== */";
    private const string DataPrefix = "/* colors: ";

    // The defaults are LiveSplit's.
    public static readonly ThemeColorInfo[] ColorList =
    {
        new ThemeColorInfo("ahead_gaining", "Ahead of PB, gaining time", "#00CC36"),
        new ThemeColorInfo("ahead_losing", "Ahead of PB, losing time", "#52CC73"),
        new ThemeColorInfo("behind_gaining", "Behind PB, gaining time", "#CC5C52"),
        new ThemeColorInfo("behind_losing", "Behind PB, losing time", "#CC1200"),
        new ThemeColorInfo("best", "Best segment / best split (gold)", "#D8AF1F"),
        new ThemeColorInfo("not_running", "Timer not running", "#ACACAC"),
        new ThemeColorInfo("paused", "Timer paused", "#6E6E6E"),
        new ThemeColorInfo("text", "Normal text", "#FFFFFF"),
        new ThemeColorInfo("background", "Window background", "#0F0F0F"),
    };

    // The CSS typed by the user, without the colors block.
    public string Css { get; set; } = "";

    // False means no colors block is written at all.
    public bool UseColors { get; set; } = true;

    // Color key to hex text like "#00CC36".
    public Dictionary<string, string> Colors { get; } = new Dictionary<string, string>();

    public ThemeFile()
    {
        foreach (ThemeColorInfo info in ColorList)
        {
            Colors[info.Key] = info.DefaultHex;
        }
        Css = "";
    }

    public static ThemeFile Load(string path)
    {
        string text = File.ReadAllText(path).Replace("\r\n", "\n");
        ThemeFile file = new ThemeFile();

        int start = text.IndexOf(StartMarker, StringComparison.Ordinal);
        int end = text.IndexOf(EndMarker, StringComparison.Ordinal);

        if (start >= 0 && end > start)
        {
            string block = text.Substring(start, end - start);
            file.ReadColorData(block);
            file.UseColors = true;
            file.Css = (text.Substring(0, start) + text.Substring(end + EndMarker.Length)).Trim('\n') + "\n";
        }
        else
        {
            file.UseColors = false;
            file.Css = text;
        }

        return file;
    }

    private void ReadColorData(string block)
    {
        int dataStart = block.IndexOf(DataPrefix, StringComparison.Ordinal);
        if (dataStart < 0)
        {
            return;
        }

        dataStart += DataPrefix.Length;
        int dataEnd = block.IndexOf("*/", dataStart, StringComparison.Ordinal);
        if (dataEnd < 0)
        {
            return;
        }

        string data = block.Substring(dataStart, dataEnd - dataStart).Trim();
        foreach (string pair in data.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=');
            if (parts.Length == 2 && Colors.ContainsKey(parts[0].Trim()))
            {
                Colors[parts[0].Trim()] = parts[1].Trim();
            }
        }
    }

    public void Save(string path)
    {
        string folder = Path.GetDirectoryName(path) ?? "";
        if (folder.Length > 0)
        {
            Directory.CreateDirectory(folder);
        }

        string text = Css.Replace("\r\n", "\n").TrimEnd('\n') + "\n";
        if (UseColors)
        {
            text += "\n" + BuildColorBlock();
        }
        File.WriteAllText(path, text);
    }

    // The CSS rules for the picked colors. Later rules win over earlier ones, so the order matters.
    private string BuildColorBlock()
    {
        StringBuilder data = new StringBuilder();
        foreach (ThemeColorInfo info in ColorList)
        {
            data.Append(info.Key).Append('=').Append(Colors[info.Key]).Append(';');
        }

        StringBuilder css = new StringBuilder();
        css.AppendLine(StartMarker);
        css.AppendLine(DataPrefix + data + " */");
        css.AppendLine();
        css.AppendLine(".window.main-window {");
        css.AppendLine("    background-color: " + Colors["background"] + ";");
        css.AppendLine("    color: " + Colors["text"] + ";");
        css.AppendLine("}");
        css.AppendLine();
        css.AppendLine(TimerRule("", ".delta", Colors["ahead_gaining"], false));
        css.AppendLine(TimerRule(".losing", ".delta.losing", Colors["ahead_losing"], false));
        css.AppendLine(TimerRule(".behind", ".delta.behind", Colors["behind_gaining"], false));
        css.AppendLine(TimerRule(".behind.losing", ".delta.behind.losing", Colors["behind_losing"], false));
        css.AppendLine(TimerRule(".delay", null, Colors["not_running"], false));
        css.AppendLine(TimerRule(".paused", null, Colors["paused"], false));
        css.AppendLine(TimerRule(".best-split", ".delta.best-split, .delta.best-segment", Colors["best"], true));
        css.AppendLine(EndMarker);
        return css.ToString();
    }

    // One rule that colors the big timer (and its seconds and millis labels) for a state,
    // plus the split deltas for that state when a delta selector is given.
    private static string TimerRule(string timerState, string? deltaSelector, string color, bool important)
    {
        List<string> selectors = new List<string>
        {
            ".timer" + timerState,
            ".timer" + timerState + " .timer-seconds",
            ".timer" + timerState + " .timer-millis",
        };
        if (deltaSelector != null)
        {
            selectors.Add(deltaSelector);
        }

        string flag = important ? " !important" : "";
        return string.Join(",\n", selectors) + " {\n    color: " + color + flag + ";\n}\n";
    }
}
