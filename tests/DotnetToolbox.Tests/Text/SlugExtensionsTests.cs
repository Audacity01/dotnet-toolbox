using System.Text.RegularExpressions;
using DotnetToolbox.Text;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Text;

public partial class SlugExtensionsTests
{
    [Theory]
    [InlineData("Hello World! This is a test.", "hello-world-this-is-a-test")]
    [InlineData("  --Hello--World--  ", "hello-world")]
    [InlineData("C# 14 & .NET 10", "c-14-net-10")]
    [InlineData("Don't stop", "dont-stop")]
    [InlineData("Rock ’n’ roll", "rock-n-roll")]
    [InlineData("", "")]
    [InlineData("!!!", "")]
    public void ToSlug_handles_ascii_text(string input, string expected) =>
        input.ToSlug().ShouldBe(expected);

    [Theory]
    [InlineData("Crème Brûlée", "creme-brulee")]
    [InlineData("Ærøskøbing", "aeroskobing")]
    [InlineData("Straße", "strasse")]
    [InlineData("Łódź", "lodz")]
    [InlineData("İstanbul", "istanbul")]
    [InlineData("ﬁnancial", "financial")]
    [InlineData("ＡＢＣ１２３", "abc123")]
    [InlineData("naïve café", "naive-cafe")]
    [InlineData("Œuvre", "oeuvre")]
    [InlineData("Þór Guðrún", "thor-gudrun")]
    [InlineData("Đorđe", "dorde")]
    [InlineData("Diyarbakır", "diyarbakir")]
    public void ToSlug_removes_accents_instead_of_dropping_letters(string input, string expected) =>
        // Regression: the old ToSlug deleted every non-ASCII letter, so "Crème" became "crme".
        input.ToSlug().ShouldBe(expected);

    [Fact]
    public void ToSlug_treats_emoji_and_other_scripts_as_separators() =>
        "Ship it 🚀 now Привет".ToSlug().ShouldBe("ship-it-now");

    [Theory]
    [InlineData("abc\uD800def", "abc-def")]
    [InlineData("abc\uDC00", "abc")]
    [InlineData("𝐀𝐁 bold", "ab-bold")]
    public void ToSlug_tolerates_ill_formed_utf16_and_decomposes_supplementary_letters(string input, string expected) =>
        input.ToSlug().ShouldBe(expected);

    [Theory]
    [InlineData("the quick brown fox", 9, "the-quick")]
    [InlineData("the quick brown fox", 10, "the-quick")]
    [InlineData("the quick brown fox", 11, "the-quick")]
    [InlineData("supercalifragilistic", 5, "super")]
    [InlineData("short", 50, "short")]
    public void ToSlug_with_maxLength_cuts_at_a_word_boundary(string input, int maxLength, string expected) =>
        input.ToSlug(maxLength).ShouldBe(expected);

    [Fact]
    public void ToSlug_validates_arguments()
    {
        Should.Throw<ArgumentNullException>(() => ((string)null!).ToSlug());
        Should.Throw<ArgumentOutOfRangeException>(() => "abc".ToSlug(0));
    }

    [Property]
    public bool ToSlug_output_is_lowercase_ascii_words_joined_by_single_hyphens(string? input)
    {
        var slug = (input ?? string.Empty).ToSlug();
        return slug.Length == 0 || SlugShape().IsMatch(slug);
    }

    [Property]
    public bool ToSlug_is_idempotent(string? input)
    {
        var slug = (input ?? string.Empty).ToSlug();
        return slug.ToSlug() == slug;
    }

    [Property]
    public bool ToSlug_never_exceeds_maxLength(string? input, byte max)
    {
        var maxLength = max + 1;
        return (input ?? string.Empty).ToSlug(maxLength).Length <= maxLength;
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugShape();
}
