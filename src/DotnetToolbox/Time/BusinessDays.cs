namespace DotnetToolbox.Time;

/// <summary>Counts business days (Monday to Friday), optionally skipping holidays.</summary>
public static class BusinessDays
{
    /// <summary>
    /// Counts the business days after <paramref name="start"/> up to and including <paramref name="end"/>,
    /// so Friday to the following Monday is 1. The result is negative when <paramref name="end"/> is before
    /// <paramref name="start"/>.
    /// </summary>
    /// <param name="start">The day to count from (not counted).</param>
    /// <param name="end">The day to count to (counted when it is a business day).</param>
    /// <returns>The signed number of business days; runs in constant time for any range.</returns>
    public static int Between(DateOnly start, DateOnly end)
    {
        if (end < start)
        {
            return -Between(end, start);
        }

        return WeekdaysUpTo(end.DayNumber) - WeekdaysUpTo(start.DayNumber);
    }

    /// <summary>
    /// Counts the business days after <paramref name="start"/> up to and including <paramref name="end"/>,
    /// leaving out the given holidays. Holidays that fall on a weekend or outside the range are ignored.
    /// </summary>
    /// <param name="start">The day to count from (not counted).</param>
    /// <param name="end">The day to count to (counted when it is a business day and not a holiday).</param>
    /// <param name="holidays">Days that are not business days; duplicates are allowed.</param>
    /// <returns>The signed number of business days; negative when <paramref name="end"/> is before <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="holidays"/> is <see langword="null"/>.</exception>
    public static int Between(DateOnly start, DateOnly end, IEnumerable<DateOnly> holidays)
    {
        ArgumentNullException.ThrowIfNull(holidays);
        if (end < start)
        {
            return -Between(end, start, holidays);
        }

        var excluded = holidays
            .Where(day => day > start && day <= end && IsWeekday(day))
            .Distinct()
            .Count();
        return Between(start, end) - excluded;
    }

    private static bool IsWeekday(DateOnly day) => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    // Number of weekdays in day numbers 0..dayNumber. Day number 0 (0001-01-01) is a Monday,
    // so the first five days of every seven-day block are Monday to Friday.
    private static int WeekdaysUpTo(int dayNumber)
    {
        var days = dayNumber + 1;
        return (days / 7 * 5) + Math.Min(days % 7, 5);
    }
}
