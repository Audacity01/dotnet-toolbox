using DotnetToolbox.Time;
using FsCheck;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Time;

public class BusinessDaysTests
{
    // 2026-12-07 is a Monday.
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [Theory]
    [InlineData(0, 0)] // same day
    [InlineData(1, 1)] // Mon -> Tue
    [InlineData(4, 4)] // Mon -> Fri
    [InlineData(5, 4)] // Mon -> Sat
    [InlineData(6, 4)] // Mon -> Sun
    [InlineData(7, 5)] // Mon -> next Mon
    [InlineData(14, 10)]
    public void Counts_weekdays_after_start_up_to_end(int days, int expected) =>
        BusinessDays.Between(Monday, Monday.AddDays(days)).ShouldBe(expected);

    [Fact]
    public void Friday_to_Monday_is_one_business_day() =>
        BusinessDays.Between(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14)).ShouldBe(1);

    [Fact]
    public void Reversed_range_is_negative() =>
        BusinessDays.Between(Monday.AddDays(7), Monday).ShouldBe(-5);

    [Fact]
    public void Whole_calendar_range_is_computed_without_looping() =>
        BusinessDays.Between(DateOnly.MinValue, DateOnly.MaxValue).ShouldBe(2_608_614);

    [Fact]
    public void Holidays_on_weekdays_inside_the_range_are_excluded_once()
    {
        DateOnly[] holidays =
        [
            new(2026, 12, 25), // Friday, inside
            new(2026, 12, 25), // duplicate
            new(2026, 12, 26), // Saturday, already not a business day
            new(2026, 12, 21), // Monday, which is the start day and so not counted anyway
            new(2027, 1, 1), // Friday, outside
        ];

        BusinessDays.Between(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28), holidays).ShouldBe(4);
        BusinessDays.Between(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 21), holidays).ShouldBe(-4);
    }

    [Fact]
    public void Null_holidays_are_rejected() =>
        Should.Throw<ArgumentNullException>(() => BusinessDays.Between(Monday, Monday, null!));

    [Property]
    public bool Matches_a_day_by_day_count(DoNotSize<int> startOffset, byte length)
    {
        var start = new DateOnly(2000, 1, 1).AddDays(Math.Abs(startOffset.Item % 20_000));
        var end = start.AddDays(length);
        var expected = 0;
        for (var day = start.AddDays(1); day <= end; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                expected++;
            }
        }

        return BusinessDays.Between(start, end) == expected && BusinessDays.Between(end, start) == -expected;
    }
}
