using System.Globalization;
using DotnetToolbox.Formatting;
using FsCheck;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Formatting;

public class OrdinalExtensionsTests
{
    [Theory]
    [InlineData(0, "0th")]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(21, "21st")]
    [InlineData(101, "101st")]
    [InlineData(111, "111th")]
    [InlineData(112, "112th")]
    [InlineData(1_000_003, "1000003rd")]
    [InlineData(-1, "-1st")]
    [InlineData(-12, "-12th")]
    [InlineData(int.MaxValue, "2147483647th")]
    [InlineData(int.MinValue, "-2147483648th")]
    public void ToOrdinal_adds_the_english_suffix(int number, string expected) =>
        // Regression: the old ToOrdinal returned "0" and "-1" without a suffix.
        number.ToOrdinal().ShouldBe(expected);

    [Fact]
    public void ToOrdinal_handles_the_long_range()
    {
        long.MaxValue.ToOrdinal().ShouldBe("9223372036854775807th");
        long.MinValue.ToOrdinal().ShouldBe("-9223372036854775808th");
        5_000_000_002L.ToOrdinal().ShouldBe("5000000002nd");
    }

    [Fact]
    public void ToOrdinal_ignores_the_current_culture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            // ar-SA uses a different minus sign and digit shapes in some runtimes.
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            (-1).ToOrdinal().ShouldBe("-1st");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Property]
    public bool ToOrdinal_starts_with_the_invariant_number(DoNotSize<long> number)
    {
        var text = number.Item.ToOrdinal();
        var digits = number.Item.ToString(CultureInfo.InvariantCulture);
        return text.StartsWith(digits, StringComparison.Ordinal) && text.Length == digits.Length + 2;
    }
}
