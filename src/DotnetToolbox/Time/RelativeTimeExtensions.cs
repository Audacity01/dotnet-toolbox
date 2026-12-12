using System.Globalization;

namespace DotnetToolbox.Time;

/// <summary>Formats a point in time relative to now, for example <c>"5 minutes ago"</c> or <c>"in 2 days"</c>.</summary>
/// <remarks>
/// The output is English. Months count as 30 days and years as 365 days, which is the usual
/// trade-off for a short human-readable label.
/// </remarks>
public static class RelativeTimeExtensions
{
    private const long TicksPerWeek = TimeSpan.TicksPerDay * 7;
    private const long TicksPerMonth = TimeSpan.TicksPerDay * 30;
    private const long TicksPerYear = TimeSpan.TicksPerDay * 365;

    /// <summary>Describes <paramref name="value"/> relative to the current system time.</summary>
    /// <param name="value">The point in time.</param>
    /// <returns>A label such as <c>"just now"</c>, <c>"3 hours ago"</c> or <c>"in 1 week"</c>.</returns>
    public static string ToRelativeTime(this DateTimeOffset value) => value.ToRelativeTime(TimeProvider.System);

    /// <summary>Describes <paramref name="value"/> relative to the current time of <paramref name="timeProvider"/>.</summary>
    /// <param name="value">The point in time.</param>
    /// <param name="timeProvider">The clock to compare against; inject a fake one in tests.</param>
    /// <returns>A label such as <c>"just now"</c>, <c>"3 hours ago"</c> or <c>"in 1 week"</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    public static string ToRelativeTime(this DateTimeOffset value, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return Describe(value.UtcTicks - timeProvider.GetUtcNow().UtcTicks);
    }

    /// <summary>Describes <paramref name="value"/> relative to the current system time.</summary>
    /// <param name="value">
    /// The point in time. <see cref="DateTimeKind.Utc"/> values are compared as UTC; <see cref="DateTimeKind.Local"/>
    /// and <see cref="DateTimeKind.Unspecified"/> values are read as local time.
    /// </param>
    /// <returns>A label such as <c>"just now"</c>, <c>"3 hours ago"</c> or <c>"in 1 week"</c>.</returns>
    public static string ToRelativeTime(this DateTime value) => value.ToRelativeTime(TimeProvider.System);

    /// <summary>Describes <paramref name="value"/> relative to the current time of <paramref name="timeProvider"/>.</summary>
    /// <param name="value">
    /// The point in time. <see cref="DateTimeKind.Utc"/> values are compared as UTC; <see cref="DateTimeKind.Local"/>
    /// and <see cref="DateTimeKind.Unspecified"/> values are read in the provider's <see cref="TimeProvider.LocalTimeZone"/>.
    /// </param>
    /// <param name="timeProvider">The clock and local time zone to use; inject a fake one in tests.</param>
    /// <returns>A label such as <c>"just now"</c>, <c>"3 hours ago"</c> or <c>"in 1 week"</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is <see langword="null"/>.</exception>
    public static string ToRelativeTime(this DateTime value, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        var utcTicks = value.Ticks;
        if (value.Kind != DateTimeKind.Utc)
        {
            var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
            utcTicks -= timeProvider.LocalTimeZone.GetUtcOffset(local).Ticks;
        }

        return Describe(utcTicks - timeProvider.GetUtcNow().UtcTicks);
    }

    // Positive ticks are in the future. DateTime and DateTimeOffset ranges keep |ticks| far below long.MaxValue.
    private static string Describe(long ticks)
    {
        var magnitude = Math.Abs(ticks);
        if (magnitude < TimeSpan.TicksPerMinute)
        {
            return "just now";
        }

        var (count, unit) = magnitude switch
        {
            < TimeSpan.TicksPerHour => (magnitude / TimeSpan.TicksPerMinute, "minute"),
            < TimeSpan.TicksPerDay => (magnitude / TimeSpan.TicksPerHour, "hour"),
            < TicksPerWeek => (magnitude / TimeSpan.TicksPerDay, "day"),
            < TicksPerMonth => (magnitude / TicksPerWeek, "week"),
            < TicksPerYear => (magnitude / TicksPerMonth, "month"),
            _ => (magnitude / TicksPerYear, "year"),
        };

        var amount = string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? string.Empty : "s")}");
        return ticks > 0 ? "in " + amount : amount + " ago";
    }
}
