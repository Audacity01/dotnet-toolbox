namespace DotnetToolbox.Formatting;

/// <summary>The unit system used by <see cref="FileSize.Format(long, FileSizeUnits, IFormatProvider?)"/>.</summary>
public enum FileSizeUnits
{
    /// <summary>IEC binary units: powers of 1024: B, KiB, MiB, GiB, TiB, PiB, EiB.</summary>
    Iec = 0,

    /// <summary>SI decimal units: powers of 1000: B, kB, MB, GB, TB, PB, EB.</summary>
    Si = 1,
}
