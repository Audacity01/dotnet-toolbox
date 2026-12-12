using DotnetToolbox.Extensions;
using DotnetToolbox.Helpers;

namespace DotnetToolbox.Tests;

/// <summary>
/// Pins the behaviour of the helpers that are kept, before they are hardened.
/// Each hardening commit replaces the matching tests with focused ones.
/// </summary>
public class CharacterizationTests
{
    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(112, "112th")]
    [InlineData(121, "121st")]
    public void ToOrdinal_adds_the_english_suffix(int number, string expected) =>
        number.ToOrdinal().ShouldBe(expected);

    [Fact]
    public void ToSlug_lowercases_and_hyphenates_ascii_text() =>
        "Hello World! This is a test.".ToSlug().ShouldBe("hello-world-this-is-a-test");

    [Fact]
    public void BusinessDaysBetween_counts_weekdays_after_start_up_to_end() =>
        DateTimeHelpers.BusinessDaysBetween(new DateTime(2026, 12, 11), new DateTime(2026, 12, 14)).ShouldBe(1);

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1024, "1 KB")]
    public void FormatFileSize_scales_by_1024(long bytes, string expected) =>
        FileUtils.FormatFileSize(bytes).ShouldBe(expected);

    [Fact]
    public void IsValidCreditCard_accepts_a_luhn_valid_test_number() =>
        ValidationHelper.IsValidCreditCard("4111 1111 1111 1111").ShouldBeTrue();

    [Fact]
    public void Gcd_and_small_factorials_are_correct()
    {
        MathHelper.GCD(12, 18).ShouldBe(6);
        MathHelper.Factorial(5).ShouldBe(120);
        MathHelper.IsPrime(97).ShouldBeTrue();
    }

    [Fact]
    public void Result_maps_successes_and_carries_failures()
    {
        Result.Ok(2).Map(x => x * 21).Value.ShouldBe(42);
        Result.Fail<int>("boom").Map(x => x * 21).Error.ShouldBe("boom");
    }
}
