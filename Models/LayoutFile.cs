using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LibreSplitEditor;

// What kind of JSON value a layout setting holds. Auto means a new row whose type
// is worked out from the text when it is saved.
public enum SettingKind
{
    Auto,
    Text,
    Bool,
    Number,
    Json
}

// One setting of a component, for example show_category = true.
public class LayoutSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public SettingKind Kind { get; set; } = SettingKind.Auto;

    // Shown in the grid so you can see how the value will be written.
    public string KindName
    {
        get
        {
            switch (Kind)
            {
                case SettingKind.Text: return "text";
                case SettingKind.Bool: return "true/false";
                case SettingKind.Number: return "number";
                case SettingKind.Json: return "list/object (JSON)";
                default: return "auto";
            }
        }
    }
}

// One entry of a layout: a component that is switched on or off, with its settings.
public class LayoutComponent
{
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public ObservableCollection<LayoutSetting> Settings { get; } = new ObservableCollection<LayoutSetting>();

    // The original JSON of this entry, so keys this editor does not know about survive saving.
    public JsonObject? Raw { get; set; }
}

// A LibreSplit layout file: a JSON array of components, in the order they appear in the window.
public class LayoutFile
{
    public ObservableCollection<LayoutComponent> Components { get; } = new ObservableCollection<LayoutComponent>();

    public static LayoutFile Load(string path)
    {
        JsonDocumentOptions options = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        JsonNode? node = JsonNode.Parse(File.ReadAllText(path), null, options);
        if (node is not JsonArray array)
        {
            throw new FormatException("A layout file must be a JSON array of components.");
        }

        LayoutFile file = new LayoutFile();
        foreach (JsonNode? entryNode in array)
        {
            if (entryNode is not JsonObject entry)
            {
                continue;
            }

            LayoutComponent component = new LayoutComponent();
            component.Raw = entry;
            component.Name = ReadText(entry["name"]);
            component.Enabled = !(entry["enabled"] is JsonValue enabledValue
                && enabledValue.TryGetValue<bool>(out bool enabled)
                && !enabled);

            if (entry["settings"] is JsonObject settings)
            {
                foreach (var pair in settings)
                {
                    component.Settings.Add(ReadSetting(pair.Key, pair.Value));
                }
            }

            file.Components.Add(component);
        }
        return file;
    }

    private static string ReadText(JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out string? text))
        {
            return text ?? "";
        }
        return "";
    }

    private static LayoutSetting ReadSetting(string key, JsonNode? valueNode)
    {
        LayoutSetting setting = new LayoutSetting();
        setting.Key = key;

        if (valueNode is JsonValue value)
        {
            if (value.TryGetValue<string>(out string? text))
            {
                setting.Kind = SettingKind.Text;
                setting.Value = text ?? "";
            }
            else if (value.TryGetValue<bool>(out bool flag))
            {
                setting.Kind = SettingKind.Bool;
                setting.Value = flag ? "true" : "false";
            }
            else
            {
                setting.Kind = SettingKind.Number;
                setting.Value = value.ToJsonString();
            }
        }
        else if (valueNode != null)
        {
            setting.Kind = SettingKind.Json;
            setting.Value = valueNode.ToJsonString();
        }
        else
        {
            setting.Kind = SettingKind.Text;
            setting.Value = "";
        }
        return setting;
    }

    public void Save(string path)
    {
        JsonArray array = new JsonArray();
        int number = 0;

        foreach (LayoutComponent component in Components)
        {
            number++;
            if (string.IsNullOrWhiteSpace(component.Name))
            {
                throw new FormatException($"Component {number} has no name.");
            }

            JsonObject entry = component.Raw != null ? (JsonObject)component.Raw.DeepClone() : new JsonObject();
            entry["name"] = component.Name.Trim();
            entry["enabled"] = component.Enabled;

            if (component.Settings.Count == 0)
            {
                entry.Remove("settings");
            }
            else
            {
                JsonObject settings = new JsonObject();
                foreach (LayoutSetting setting in component.Settings)
                {
                    if (string.IsNullOrWhiteSpace(setting.Key))
                    {
                        throw new FormatException($"A setting of \"{component.Name}\" has no key.");
                    }
                    settings[setting.Key.Trim()] = ToJson(component.Name, setting);
                }
                entry["settings"] = settings;
            }

            array.Add(entry);
        }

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
        File.WriteAllText(path, array.ToJsonString(options) + "\n");
    }

    private static JsonNode? ToJson(string componentName, LayoutSetting setting)
    {
        string text = setting.Value.Trim();
        SettingKind kind = setting.Kind;

        if (kind == SettingKind.Auto)
        {
            kind = GuessKind(text);
        }

        switch (kind)
        {
            case SettingKind.Bool:
                if (text.Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    return JsonValue.Create(true);
                }
                if (text.Equals("false", StringComparison.OrdinalIgnoreCase))
                {
                    return JsonValue.Create(false);
                }
                throw new FormatException($"{componentName} / {setting.Key}: must be true or false, but it is \"{setting.Value}\".");

            case SettingKind.Number:
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long whole))
                {
                    return JsonValue.Create(whole);
                }
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double fraction))
                {
                    return JsonValue.Create(fraction);
                }
                throw new FormatException($"{componentName} / {setting.Key}: must be a number, but it is \"{setting.Value}\".");

            case SettingKind.Json:
                try
                {
                    return JsonNode.Parse(text);
                }
                catch (JsonException)
                {
                    throw new FormatException($"{componentName} / {setting.Key}: the list/object is not valid JSON.");
                }

            default:
                // Text keeps the value exactly as typed, spaces included.
                return JsonValue.Create(setting.Value);
        }
    }

    private static SettingKind GuessKind(string text)
    {
        if (text.Equals("true", StringComparison.OrdinalIgnoreCase) || text.Equals("false", StringComparison.OrdinalIgnoreCase))
        {
            return SettingKind.Bool;
        }
        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            return SettingKind.Number;
        }
        if (text.StartsWith("[") || text.StartsWith("{"))
        {
            return SettingKind.Json;
        }
        return SettingKind.Text;
    }
}
