namespace DotnetToolbox.Formatting;

/// <summary>Formats byte counts for people, for example <c>1.5 KiB</c> or <c>3.2 GB</c>.</summary>
public static class FileSize
{
    private static readonly string[] BinaryLabels = ["B", "KiB", "MiB", "GiB", "TiB", "PiB", "EiB"];
    private static readonly string[] DecimalLabels = ["B", "kB", "MB", "GB", "TB", "PB", "EB"];

    /// <summary>Formats a byte count with up to two decimals in the largest unit that keeps the value below 1024 (or 1000).</summary>
    /// <param name="bytes">The size in bytes; negative values (deltas) are formatted with a minus sign.</param>
    /// <param name="units">IEC units (1024, KiB) or SI units (1000, kB).</param>
    /// <param name="provider">The culture for the number; <see langword="null"/> uses the current culture.</param>
    /// <returns>For example <c>"512 B"</c>, <c>"1.5 KiB"</c> or <c>"8 EiB"</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="units"/> is not a defined value.</exception>
    public static string Format(long bytes, FileSizeUnits units = FileSizeUnits.Iec, IFormatProvider? provider = null)
    {
        var (step, labels) = units switch
        {
            FileSizeUnits.Iec => (1024d, BinaryLabels),
            FileSizeUnits.Si => (1000d, DecimalLabels),
            _ => throw new ArgumentOutOfRangeException(nameof(units), units, "Unknown file size unit system."),
        };

        // Converting to double first keeps long.MinValue safe; Math.Abs(long.MinValue) would throw.
        var magnitude = Math.Abs((double)bytes);
        var order = 0;
        while (magnitude >= step && order < labels.Length - 1)
        {
            magnitude /= step;
            order++;
        }

        if (order == 0)
        {
            return bytes.ToString(provider) + " B";
        }

        // Rounding can carry into the next unit: 1,048,575 bytes is 1023.999 KiB, which prints as 1 MiB.
        var rounded = Math.Round(magnitude, 2, MidpointRounding.AwayFromZero);
        if (rounded >= step && order < labels.Length - 1)
        {
            rounded = Math.Round(rounded / step, 2, MidpointRounding.AwayFromZero);
            order++;
        }

        var signed = bytes < 0 ? -rounded : rounded;
        return signed.ToString("0.##", provider) + " " + labels[order];
    }
}
