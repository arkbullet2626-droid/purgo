using System.Globalization;

namespace Purgo.Core.SystemInfo;

public static class ByteFormatter
{
    private static readonly string[] Units = ["bytes", "KB", "MB", "GB", "TB"];

    /// <summary>Formats a size the way File Explorer does (1 KB = 1024 bytes), e.g. "212 GB" or "1.4 GB".</summary>
    public static string Format(long bytes)
    {
        if (bytes < 0) return "Unknown";
        if (bytes < 1024) return bytes.ToString(CultureInfo.CurrentCulture) + " bytes";

        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        var format = value >= 100 ? "0" : value >= 10 ? "0.#" : "0.##";
        return value.ToString(format, CultureInfo.CurrentCulture) + " " + Units[unit];
    }
}
