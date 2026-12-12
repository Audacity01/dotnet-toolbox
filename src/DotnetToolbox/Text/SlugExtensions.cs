using System.Globalization;
using System.Text;

namespace DotnetToolbox.Text;

/// <summary>Builds URL-safe slugs such as <c>creme-brulee-recipe</c>.</summary>
public static class SlugExtensions
{
    /// <summary>
    /// Converts text to a lowercase ASCII slug: Latin letters and digits are kept without their accents
    /// (ß becomes ss, æ becomes ae), apostrophes are dropped, and every other run of characters, including
    /// letters of other scripts and emoji, becomes a single hyphen.
    /// </summary>
    /// <param name="value">The text to convert.</param>
    /// <returns>The slug, for example <c>"Crème Brûlée!"</c> becomes <c>"creme-brulee"</c>; empty when nothing is left.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public static string ToSlug(this string value) => value.ToSlug(int.MaxValue);

    /// <summary>
    /// Converts text to a lowercase ASCII slug of at most <paramref name="maxLength"/> characters,
    /// cutting at the last hyphen that fits so words are not split.
    /// </summary>
    /// <param name="value">The text to convert.</param>
    /// <param name="maxLength">The maximum length of the slug; must be at least 1.</param>
    /// <returns>The slug, never longer than <paramref name="maxLength"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength"/> is less than 1.</exception>
    public static string ToSlug(this string value, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);

        // FormKD splits accented letters into base letter + combining mark and maps
        // compatibility forms (ligatures, full-width letters) to their plain equivalents.
        var decomposed = ReplaceLoneSurrogates(value).Normalize(NormalizationForm.FormKD);
        var slug = new StringBuilder(Math.Min(decomposed.Length, maxLength));
        var pendingHyphen = false;

        foreach (var c in decomposed)
        {
            // Apostrophes and combining accents vanish without splitting the word.
            if (c is '\'' or '’' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(c);
            var replacement = char.IsAsciiLetterOrDigit(lower) ? null : Transliterate(lower);
            if (replacement is null && !char.IsAsciiLetterOrDigit(lower))
            {
                pendingHyphen = slug.Length > 0;
                continue;
            }

            if (pendingHyphen)
            {
                slug.Append('-');
                pendingHyphen = false;
            }

            _ = replacement is null ? slug.Append(lower) : slug.Append(replacement);
        }

        return Truncate(slug, maxLength);
    }

    // string.Normalize throws on ill-formed UTF-16, so unpaired surrogates become separators first.
    private static string ReplaceLoneSurrogates(string value)
    {
        if (value.AsSpan().IndexOfAnyInRange('\uD800', '\uDFFF') < 0)
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
            {
                builder.Append(c).Append(value[++i]);
            }
            else
            {
                builder.Append(char.IsSurrogate(c) ? ' ' : c);
            }
        }

        return builder.ToString();
    }

    // Letters that FormKD does not decompose into an ASCII base letter.
    private static string? Transliterate(char c) => c switch
    {
        'ß' => "ss",
        'æ' => "ae",
        'œ' => "oe",
        'ø' => "o",
        'đ' or 'ð' => "d",
        'ł' => "l",
        'þ' => "th",
        'ı' => "i",
        _ => null,
    };

    private static string Truncate(StringBuilder slug, int maxLength)
    {
        if (slug.Length <= maxLength)
        {
            return slug.ToString();
        }

        // Prefer the last word boundary that fits; fall back to a hard cut for a single long word.
        var cut = maxLength;
        if (slug[maxLength] != '-')
        {
            for (var i = maxLength - 1; i > 0; i--)
            {
                if (slug[i] == '-')
                {
                    cut = i;
                    break;
                }
            }
        }

        return slug.ToString(0, cut);
    }
}
