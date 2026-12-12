using System.Globalization;

namespace DotnetToolbox.Formatting;

/// <summary>Formats integers as English ordinals: 1st, 2nd, 3rd, 4th, 11th, 21st, ...</summary>
public static class OrdinalExtensions
{
    /// <summary>Formats <paramref name="number"/> as an English ordinal.</summary>
    /// <param name="number">Any integer; 0 becomes <c>"0th"</c> and negatives keep their sign (<c>"-1st"</c>).</param>
    /// <returns>The number in invariant-culture digits followed by st, nd, rd or th.</returns>
    public static string ToOrdinal(this int number) => ((long)number).ToOrdinal();

    /// <summary>Formats <paramref name="number"/> as an English ordinal.</summary>
    /// <param name="number">Any integer; 0 becomes <c>"0th"</c> and negatives keep their sign (<c>"-1st"</c>).</param>
    /// <returns>The number in invariant-culture digits followed by st, nd, rd or th.</returns>
    public static string ToOrdinal(this long number)
    {
        // number % 100 is in [-99, 99], so Math.Abs cannot overflow even for long.MinValue.
        var lastTwoDigits = Math.Abs(number % 100);
        var suffix = lastTwoDigits is >= 11 and <= 13
            ? "th"
            : (lastTwoDigits % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th",
            };

        return number.ToString(CultureInfo.InvariantCulture) + suffix;
    }
}
