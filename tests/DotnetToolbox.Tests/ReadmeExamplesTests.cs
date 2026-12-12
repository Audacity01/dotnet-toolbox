using System.Globalization;
using System.Numerics;
using DotnetToolbox.Formatting;
using DotnetToolbox.Json;
using DotnetToolbox.Numerics;
using DotnetToolbox.Resilience;
using DotnetToolbox.Results;
using DotnetToolbox.Text;
using DotnetToolbox.Time;
using DotnetToolbox.Validation;
using Microsoft.Extensions.Time.Testing;

namespace DotnetToolbox.Tests;

/// <summary>
/// Keeps the examples in README.md and src/DotnetToolbox/README.md (the NuGet readme) honest:
/// each test mirrors one README section and asserts the output it documents.
/// </summary>
public class ReadmeExamplesTests
{
    [Fact]
    public void Text()
    {
        "Crème Brûlée: 10 tips!".ToSlug().ShouldBe("creme-brulee-10-tips");
        "Ærøskøbing Straße".ToSlug().ShouldBe("aeroskobing-strasse");
        "The quick brown fox".ToSlug(maxLength: 12).ShouldBe("the-quick");
    }

    [Fact]
    public void Time()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);

        now.AddMinutes(-5).ToRelativeTime(clock).ShouldBe("5 minutes ago");
        now.AddDays(3).ToRelativeTime(clock).ShouldBe("in 3 days");
        now.UtcDateTime.AddHours(-2).ToRelativeTime(clock).ShouldBe("2 hours ago");

        BusinessDays.Between(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14)).ShouldBe(1);
        BusinessDays.Between(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28),
            holidays: [new DateOnly(2026, 12, 25)]).ShouldBe(4);
    }

    [Fact]
    public void Formatting()
    {
        1.ToOrdinal().ShouldBe("1st");
        112.ToOrdinal().ShouldBe("112th");
        FileSize.Format(1_572_864, FileSizeUnits.Iec, CultureInfo.InvariantCulture).ShouldBe("1.5 MiB");
        FileSize.Format(1_500_000, FileSizeUnits.Si, CultureInfo.InvariantCulture).ShouldBe("1.5 MB");
        FileSize.Format(1_048_575, FileSizeUnits.Iec, CultureInfo.InvariantCulture).ShouldBe("1 MiB");
    }

    [Fact]
    public void Validation()
    {
        Luhn.IsValid("4111 1111 1111 1111").ShouldBeTrue();
        Luhn.IsValid("4111 1111 1111 1112").ShouldBeFalse();
        Luhn.ComputeCheckDigit("7992739871").ShouldBe(3);
    }

    [Fact]
    public void Json()
    {
        JsonMerge.Merge(
            """{"Logging":{"Level":"Information","Console":true},"Hosts":["a"]}""",
            """{"Logging":{"Level":"Debug"},"Hosts":["b"]}""")
            .ShouldBe("""{"Logging":{"Level":"Debug","Console":true},"Hosts":["b"]}""");

        JsonMerge.Merge("""{"Hosts":["a"]}""", """{"Hosts":["b"]}""", JsonArrayMergeMode.Concat)
            .ShouldBe("""{"Hosts":["a","b"]}""");
    }

    [Fact]
    public void Results()
    {
        static Result<int> ParsePort(string text) =>
            int.TryParse(text, CultureInfo.InvariantCulture, out var port) && port is > 0 and < 65536
                ? Result.Ok(port)
                : Result.Fail<int>($"'{text}' is not a valid port");

        ParsePort("8080").Map(port => $"http://localhost:{port}").ToString().ShouldBe("Ok(http://localhost:8080)");
        ParsePort("99999").Match(port => "ok", error => error).ShouldBe("'99999' is not a valid port");
    }

    [Fact]
    public void Numerics()
    {
        IntegerMath.Gcd(-12, 18).ShouldBe(6);
        IntegerMath.Lcm(50_000, 50_000).ShouldBe(50_000);
        IntegerMath.Factorial<long>(20).ShouldBe(2_432_902_008_176_640_000L);
        IntegerMath.Factorial<BigInteger>(25).ToString(CultureInfo.InvariantCulture).ShouldBe("15511210043330985984000000");
        Should.Throw<OverflowException>(() => IntegerMath.Factorial<long>(21));
        IntegerMath.IsPrime(int.MaxValue).ShouldBeTrue();
        IntegerMath.IsPrime(18_446_744_073_709_551_557UL).ShouldBeTrue();
    }

    [Fact]
    public async Task Resilience()
    {
        var log = new List<string>();
        var clock = new FakeTimeProvider();
        var options = new RetryOptions
        {
            MaxRetries = 4,
            BaseDelay = TimeSpan.FromMilliseconds(250),
            ShouldRetry = ex => ex is HttpRequestException or TimeoutException,
            OnRetry = attempt => log.Add($"retry {attempt.RetryNumber}: {attempt.Exception.Message}"),
            TimeProvider = clock,
        };
        var calls = 0;
        Task<string> GetStringAsync(CancellationToken ct) =>
            ++calls < 3 ? throw new HttpRequestException("503") : Task.FromResult("body");

        var task = Retry.ExecuteAsync(GetStringAsync, options, TestContext.Current.CancellationToken);
        while (!task.IsCompleted)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        (await task).ShouldBe("body");
        log.ShouldBe(["retry 1: 503", "retry 2: 503"]);
    }

    [Fact]
    public void Package_readme()
    {
        "Crème Brûlée: 10 tips!".ToSlug().ShouldBe("creme-brulee-10-tips");
        DateTimeOffset.UtcNow.AddMinutes(-5).ToRelativeTime().ShouldBe("5 minutes ago");
        BusinessDays.Between(new(2026, 12, 11), new(2026, 12, 14)).ShouldBe(1);
        21.ToOrdinal().ShouldBe("21st");
        FileSize.Format(1_572_864, FileSizeUnits.Iec, CultureInfo.GetCultureInfo("en-US")).ShouldBe("1.5 MiB");
        Luhn.IsValid("4111 1111 1111 1111").ShouldBeTrue();
        JsonMerge.Merge("""{"a":{"x":1}}""", """{"a":{"y":2}}""").ShouldBe("""{"a":{"x":1,"y":2}}""");
        IntegerMath.Lcm(50_000, 50_000).ShouldBe(50_000);
        Result.Try(() => int.Parse("42", CultureInfo.InvariantCulture)).Map(n => n * 2).ToString().ShouldBe("Ok(84)");
    }
}
