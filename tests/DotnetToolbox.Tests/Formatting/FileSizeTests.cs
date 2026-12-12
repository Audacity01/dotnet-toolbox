using System.Globalization;
using DotnetToolbox.Formatting;

namespace DotnetToolbox.Tests.Formatting;

public class FileSizeTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1L, "1 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1024L, "1 KiB")]
    [InlineData(1536L, "1.5 KiB")]
    [InlineData(1_048_576L, "1 MiB")]
    [InlineData(5_368_709_120L, "5 GiB")]
    [InlineData(1_125_899_906_842_624L, "1 PiB")]
    [InlineData(long.MaxValue, "8 EiB")]
    public void Iec_units_scale_by_1024(long bytes, string expected) =>
        FileSize.Format(bytes, FileSizeUnits.Iec, Invariant).ShouldBe(expected);

    [Theory]
    [InlineData(999L, "999 B")]
    [InlineData(1000L, "1 kB")]
    [InlineData(1_500_000L, "1.5 MB")]
    [InlineData(1_000_000_000_000L, "1 TB")]
    public void Si_units_scale_by_1000(long bytes, string expected) =>
        FileSize.Format(bytes, FileSizeUnits.Si, Invariant).ShouldBe(expected);

    [Theory]
    [InlineData(1_048_575L, "1 MiB")]
    [InlineData(1_048_000L, "1023.44 KiB")]
    public void Rounding_carries_into_the_next_unit(long bytes, string expected) =>
        // Regression: the old FormatFileSize printed 1,048,575 bytes as "1024 KB".
        FileSize.Format(bytes, FileSizeUnits.Iec, Invariant).ShouldBe(expected);

    [Theory]
    [InlineData(-500L, "-500 B")]
    [InlineData(-2048L, "-2 KiB")]
    [InlineData(long.MinValue, "-8 EiB")]
    public void Negative_values_scale_like_positive_ones(long bytes, string expected) =>
        // Regression: the old code never scaled negatives, so -2048 printed as "-2048 B".
        FileSize.Format(bytes, FileSizeUnits.Iec, Invariant).ShouldBe(expected);

    [Fact]
    public void Petabytes_no_longer_stop_at_terabytes() =>
        // Regression: the old unit list ended at TB, so 1 PiB printed as "1024 TB".
        FileSize.Format(1L << 50, FileSizeUnits.Iec, Invariant).ShouldBe("1 PiB");

    [Fact]
    public void The_format_provider_controls_the_decimal_separator() =>
        FileSize.Format(1536, FileSizeUnits.Iec, new CultureInfo("de-DE")).ShouldBe("1,5 KiB");

    [Fact]
    public void Defaults_are_iec_units_and_the_current_culture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
#pragma warning disable CA1305 // The point of this test is the current-culture default.
            FileSize.Format(1536).ShouldBe("1,5 KiB");
#pragma warning restore CA1305
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Unknown_units_are_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => FileSize.Format(1, (FileSizeUnits)42, Invariant));
}
