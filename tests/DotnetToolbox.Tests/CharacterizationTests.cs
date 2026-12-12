using DotnetToolbox.Helpers;

namespace DotnetToolbox.Tests;

/// <summary>
/// Pins the behaviour of the helpers that are kept, before they are hardened.
/// Each hardening commit replaces the matching tests with focused ones.
/// </summary>
public class CharacterizationTests
{
    [Fact]
    public void IsValidCreditCard_accepts_a_luhn_valid_test_number() =>
        ValidationHelper.IsValidCreditCard("4111 1111 1111 1111").ShouldBeTrue();

    [Fact]
    public void Result_maps_successes_and_carries_failures()
    {
        Result.Ok(2).Map(x => x * 21).Value.ShouldBe(42);
        Result.Fail<int>("boom").Map(x => x * 21).Error.ShouldBe("boom");
    }
}
