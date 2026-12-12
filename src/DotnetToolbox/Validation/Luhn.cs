namespace DotnetToolbox.Validation;

/// <summary>
/// The Luhn (mod 10) checksum used by payment card numbers, IMEI numbers and many other identifiers.
/// </summary>
/// <remarks>
/// A passing checksum only means the digits are internally consistent. For card numbers, also check the
/// length and issuer prefix your payment provider expects.
/// </remarks>
public static class Luhn
{
    /// <summary>Determines whether a number passes the Luhn checksum.</summary>
    /// <param name="number">
    /// ASCII digits, optionally grouped with spaces or hyphens (<c>"4111 1111 1111 1111"</c>). Any other
    /// character, including non-ASCII digits, makes the input invalid.
    /// </param>
    /// <returns><see langword="true"/> when the input has at least two digits and its checksum is 0 mod 10.</returns>
    public static bool IsValid(ReadOnlySpan<char> number)
    {
        var sum = 0;
        var digitCount = 0;
        for (var i = number.Length - 1; i >= 0; i--)
        {
            var c = number[i];
            if (IsSeparator(c))
            {
                continue;
            }

            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            // Every second digit from the right (the check digit is position 0) is doubled.
            sum = (sum + Weigh(c - '0', doubled: digitCount % 2 == 1)) % 10;
            digitCount++;
        }

        return digitCount >= 2 && sum == 0;
    }

    /// <summary>Computes the check digit to append to <paramref name="payload"/> so the result passes <see cref="IsValid"/>.</summary>
    /// <param name="payload">ASCII digits without the check digit, optionally grouped with spaces or hyphens.</param>
    /// <returns>The check digit, from 0 to 9.</returns>
    /// <exception cref="ArgumentException"><paramref name="payload"/> has no digits or contains other characters.</exception>
    public static int ComputeCheckDigit(ReadOnlySpan<char> payload)
    {
        var sum = 0;
        var digitCount = 0;
        for (var i = payload.Length - 1; i >= 0; i--)
        {
            var c = payload[i];
            if (IsSeparator(c))
            {
                continue;
            }

            if (!char.IsAsciiDigit(c))
            {
                throw new ArgumentException($"Unexpected character '{c}' at index {i}; only ASCII digits, spaces and hyphens are allowed.", nameof(payload));
            }

            // The check digit will take position 0, so the rightmost payload digit is doubled.
            sum = (sum + Weigh(c - '0', doubled: digitCount % 2 == 0)) % 10;
            digitCount++;
        }

        if (digitCount == 0)
        {
            throw new ArgumentException("The payload must contain at least one digit.", nameof(payload));
        }

        return (10 - sum) % 10;
    }

    private static bool IsSeparator(char c) => c is ' ' or '-';

    private static int Weigh(int digit, bool doubled)
    {
        if (!doubled)
        {
            return digit;
        }

        var twice = digit * 2;
        return twice > 9 ? twice - 9 : twice;
    }
}
