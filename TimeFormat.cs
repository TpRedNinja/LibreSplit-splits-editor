using System;
using System.Globalization;

namespace LibreSplitEditor;

public static class TimeFormat
{
    // Turns "1:23.456", "01:02:03.5" or "83.2" into LibreSplit's "HH:MM:SS.mmmmmm".
    // Returns null when the text is not a time.
    public static string? Normalize(string text)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return null;
        }

        string[] parts = text.Split(':');
        if (parts.Length > 3)
        {
            return null;
        }

        long hours = 0;
        long minutes = 0;

        if (!decimal.TryParse(parts[parts.Length - 1], NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal seconds))
        {
            return null;
        }

        if (parts.Length == 2)
        {
            if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
            {
                return null;
            }
        }
        else if (parts.Length == 3)
        {
            if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out hours))
            {
                return null;
            }
            if (!long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
            {
                return null;
            }
        }

        long microseconds = (long)Math.Round(seconds * 1_000_000m);
        long total = (hours * 60 + minutes) * 60 * 1_000_000L + microseconds;
        return FromMicroseconds(total);
    }

    public static string FromSeconds(double seconds)
    {
        return FromMicroseconds((long)Math.Round(seconds * 1_000_000.0));
    }

    private static string FromMicroseconds(long total)
    {
        long hours = total / 3_600_000_000L;
        long rest = total % 3_600_000_000L;
        long minutes = rest / 60_000_000L;
        rest = rest % 60_000_000L;
        long seconds = rest / 1_000_000L;
        long micro = rest % 1_000_000L;
        return $"{hours:00}:{minutes:00}:{seconds:00}.{micro:000000}";
    }
}
