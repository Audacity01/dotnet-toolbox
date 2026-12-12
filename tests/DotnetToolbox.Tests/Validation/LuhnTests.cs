using DotnetToolbox.Validation;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Validation;

public class LuhnTests
{
    [Theory]
    [InlineData("79927398713")] // the textbook example
    [InlineData("4111111111111111")] // Visa test card
    [InlineData("4111 1111 1111 1111")]
    [InlineData("4111-1111-1111-1111")]
    [InlineData("5555555555554444")] // Mastercard test card
    [InlineData("378282246310005")] // American Express test card
    [InlineData("490154203237518")] // IMEI example
    [InlineData("00")]
    [InlineData("18")]
    public void Valid_numbers_pass(string number) => Luhn.IsValid(number).ShouldBeTrue();

    [Theory]
    [InlineData("79927398710")]
    [InlineData("4111111111111112")]
    [InlineData("1234567812345678")]
    [InlineData("0")] // a single digit is not a checksum
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("4111x1111111111111")]
    [InlineData("4111.1111.1111.1111")]
    public void Invalid_numbers_fail(string number) => Luhn.IsValid(number).ShouldBeFalse();

    [Fact]
    public void Non_ascii_digits_are_rejected()
    {
        // Regression: the old check used char.IsDigit, which accepts Arabic-Indic digits (U+0660 to
        // U+0669), and then computed c - '0' on them. It accepted this 16-character string, which
        // reads 0000000000000006 and fails the checksum.
        var arabicIndic = new string('٠', 15) + "٦";

        Luhn.IsValid(arabicIndic).ShouldBeFalse();
        Luhn.IsValid("0000000000000006").ShouldBeFalse();
    }

    [Fact]
    public void Null_string_is_invalid() => Luhn.IsValid((string?)null).ShouldBeFalse();

    [Fact]
    public void Length_is_not_restricted_to_card_numbers() =>
        // The old IsValidCreditCard rejected anything outside 13 to 19 digits.
        Luhn.IsValid("49015420323751" + Luhn.ComputeCheckDigit("49015420323751")).ShouldBeTrue();

    [Theory]
    [InlineData("7992739871", 3)]
    [InlineData("411111111111111", 1)]
    [InlineData("4111 1111 1111 111", 1)]
    [InlineData("0", 0)]
    public void ComputeCheckDigit_returns_the_missing_digit(string payload, int expected) =>
        Luhn.ComputeCheckDigit(payload).ShouldBe(expected);

    [Theory]
    [InlineData("")]
    [InlineData(" - ")]
    [InlineData("12a4")]
    public void ComputeCheckDigit_rejects_payloads_without_only_digits(string payload) =>
        Should.Throw<ArgumentException>(() => Luhn.ComputeCheckDigit(payload)).ParamName.ShouldBe("payload");

    [Property]
    public Property Appending_the_check_digit_always_validates()
    {
        var digitStrings = Gen.Elements("0123456789".ToCharArray())
            .NonEmptyListOf()
            .Select(chars => new string([.. chars]))
            .ToArbitrary();

        return Prop.ForAll(digitStrings, payload =>
        {
            var check = Luhn.ComputeCheckDigit(payload);
            var full = payload + check;
            var wrong = payload + ((check + 1) % 10);
            return Luhn.IsValid(full) && !Luhn.IsValid(wrong);
        });
    }
}
