using DotnetToolbox.Time;
using Microsoft.Extensions.Time.Testing;

namespace DotnetToolbox.Tests.Time;

public class RelativeTimeExtensionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo India =
        TimeZoneInfo.CreateCustomTimeZone("Test/India", TimeSpan.FromMinutes(330), "India", "India");

    private readonly FakeTimeProvider _clock = new(Now);

    public RelativeTimeExtensionsTests() => _clock.SetLocalTimeZone(India);

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(-59, "just now")]
    [InlineData(59, "just now")]
    [InlineData(-60, "1 minute ago")]
    [InlineData(-5 * 60, "5 minutes ago")]
    [InlineData(-60 * 60, "1 hour ago")]
    [InlineData(-23 * 60 * 60, "23 hours ago")]
    [InlineData(-24 * 60 * 60, "1 day ago")]
    [InlineData(-6 * 86_400, "6 days ago")]
    [InlineData(-7 * 86_400, "1 week ago")]
    [InlineData(-29 * 86_400, "4 weeks ago")]
    [InlineData(-30 * 86_400, "1 month ago")]
    [InlineData(-364 * 86_400, "12 months ago")]
    [InlineData(-365 * 86_400, "1 year ago")]
    [InlineData(-3 * 365 * 86_400, "3 years ago")]
    public void Past_values_read_as_ago(int offsetSeconds, string expected) =>
        Now.AddSeconds(offsetSeconds).ToRelativeTime(_clock).ShouldBe(expected);

    [Theory]
    [InlineData(60, "in 1 minute")]
    [InlineData(2 * 86_400, "in 2 days")]
    [InlineData(14 * 86_400, "in 2 weeks")]
    [InlineData(400 * 86_400, "in 1 year")]
    public void Future_values_read_as_in(int offsetSeconds, string expected) =>
        // Regression: the old ToRelativeTime returned "just now" for every future date.
        Now.AddSeconds(offsetSeconds).ToRelativeTime(_clock).ShouldBe(expected);

    [Fact]
    public void Utc_DateTime_is_compared_as_utc()
    {
        // Regression: the old code subtracted a UTC value from DateTime.Now, so on a
        // UTC+05:30 machine "5 minutes ago" came out as "5h ago".
        var fiveMinutesAgoUtc = Now.UtcDateTime.AddMinutes(-5);
        fiveMinutesAgoUtc.Kind.ShouldBe(DateTimeKind.Utc);

        fiveMinutesAgoUtc.ToRelativeTime(_clock).ShouldBe("5 minutes ago");
    }

    [Fact]
    public void Unspecified_DateTime_is_read_in_the_local_time_zone()
    {
        var localWallClock = new DateTime(2026, 12, 12, 15, 25, 0, DateTimeKind.Unspecified); // 09:55 UTC

        localWallClock.ToRelativeTime(_clock).ShouldBe("5 minutes ago");
    }

    [Fact]
    public void DateTimeOffset_keeps_its_own_offset()
    {
        var inIndia = new DateTimeOffset(2026, 12, 12, 17, 30, 0, TimeSpan.FromMinutes(330)); // 12:00 UTC

        inIndia.ToRelativeTime(_clock).ShouldBe("in 2 hours");
    }

    [Fact]
    public void Extreme_values_do_not_overflow()
    {
        DateTime.MinValue.ToRelativeTime(_clock).ShouldBe("2027 years ago");
        DateTimeOffset.MaxValue.ToRelativeTime(_clock).ShouldBe("in 7978 years");
    }

    [Fact]
    public void System_clock_overloads_use_the_current_time()
    {
        DateTimeOffset.UtcNow.AddHours(-3).ToRelativeTime().ShouldBe("3 hours ago");
        DateTime.UtcNow.AddDays(-2).ToRelativeTime().ShouldBe("2 days ago");
    }

    [Fact]
    public void Null_time_provider_is_rejected()
    {
        Should.Throw<ArgumentNullException>(() => Now.ToRelativeTime(null!));
        Should.Throw<ArgumentNullException>(() => DateTime.UtcNow.ToRelativeTime(null!));
    }
}
