using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace LibreSplitEditor;

// Where LibreSplit keeps its files: ~/.config/libresplit (or $XDG_CONFIG_HOME/libresplit).
public static class ConfigFolders
{
    public static string Root
    {
        get
        {
            string? configFolder = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrEmpty(configFolder))
            {
                configFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            }
            return Path.Combine(configFolder, "libresplit");
        }
    }

    public static string Splits => Path.Combine(Root, "splits");
    public static string Themes => Path.Combine(Root, "themes");
    public static string Layouts => Path.Combine(Root, "layouts");

    // The folder a file picker should open in, or null when the folder does not exist yet.
    public static async Task<IStorageFolder?> GetStartFolderAsync(IStorageProvider provider, string folder)
    {
        if (!Directory.Exists(folder))
        {
            return null;
        }
        return await provider.TryGetFolderFromPathAsync(folder);
    }
}
