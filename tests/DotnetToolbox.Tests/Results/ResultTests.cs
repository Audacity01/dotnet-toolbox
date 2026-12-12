using System.Globalization;
using DotnetToolbox.Results;

namespace DotnetToolbox.Tests.Results;

public class ResultTests
{
    [Fact]
    public void Ok_carries_a_value()
    {
        var result = Result.Ok(42);

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
        result.ToString().ShouldBe("Ok(42)");
    }

    [Fact]
    public void Fail_carries_an_error_and_has_no_value()
    {
        var result = Result.Fail<int>("not found");

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe("not found");
        result.ToString().ShouldBe("Fail(not found)");
        Should.Throw<InvalidOperationException>(() => result.Value).Message.ShouldContain("not found");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Fail_requires_a_message(string? error) =>
        // The first version (PR 5, add-config-stopwatch-result) accepted Fail(null): IsFailure with no error.
        Should.Throw<ArgumentException>(() => Result.Fail<int>(error!));

    [Fact]
    public void Ok_works_when_the_value_type_is_string() =>
        Result.Ok("text").Value.ShouldBe("text");

    [Fact]
    public void Map_transforms_successes_and_skips_failures()
    {
        Result.Ok(2).Map(x => x * 21).Value.ShouldBe(42);

        var calls = 0;
        var failed = Result.Fail<int>("boom").Map(x =>
        {
            calls++;
            return x.ToString(CultureInfo.InvariantCulture);
        });

        calls.ShouldBe(0);
        failed.Error.ShouldBe("boom");
    }

    [Fact]
    public void Bind_chains_operations_that_can_fail()
    {
        static Result<int> ParsePositive(string text) =>
            int.TryParse(text, CultureInfo.InvariantCulture, out var n) && n > 0
                ? Result.Ok(n)
                : Result.Fail<int>($"'{text}' is not a positive number");

        Result.Ok("12").Bind(ParsePositive).Value.ShouldBe(12);
        Result.Ok("-3").Bind(ParsePositive).Error.ShouldBe("'-3' is not a positive number");
        Result.Fail<string>("no input").Bind(ParsePositive).Error.ShouldBe("no input");
    }

    [Fact]
    public void Match_returns_the_branch_value()
    {
        Result.Ok(5).Match(v => $"value {v}", e => $"error {e}").ShouldBe("value 5");
        Result.Fail<int>("x").Match(v => $"value {v}", e => $"error {e}").ShouldBe("error x");
    }

    [Fact]
    public void Switch_runs_one_action()
    {
        var log = new List<string>();

        Result.Ok(1).Switch(v => log.Add($"ok {v}"), e => log.Add($"fail {e}"));
        Result.Fail<int>("bad").Switch(v => log.Add($"ok {v}"), e => log.Add($"fail {e}"));

        log.ShouldBe(["ok 1", "fail bad"]);
    }

    [Fact]
    public void GetValueOrDefault_and_TryGetValue_do_not_throw()
    {
        Result.Ok(3).GetValueOrDefault(-1).ShouldBe(3);
        Result.Fail<int>("e").GetValueOrDefault(-1).ShouldBe(-1);

        Result.Ok("a").TryGetValue(out var value).ShouldBeTrue();
        value.ShouldBe("a");
        Result.Fail<string>("e").TryGetValue(out var missing).ShouldBeFalse();
        missing.ShouldBeNull();
    }

    [Fact]
    public void Try_turns_exceptions_into_failures()
    {
        Result.Try(() => int.Parse("7", CultureInfo.InvariantCulture)).Value.ShouldBe(7);
        Result.Try<int>(() => throw new FormatException("bad digits")).Error.ShouldBe("bad digits");
        Result.Try<int>(() => throw new CustomException()).Error.ShouldBe(nameof(CustomException));
    }

    [Fact]
    public void Null_delegates_are_rejected()
    {
        var ok = Result.Ok(1);

        Should.Throw<ArgumentNullException>(() => Result.Try<int>(null!));
        Should.Throw<ArgumentNullException>(() => ok.Map<int>(null!));
        Should.Throw<ArgumentNullException>(() => ok.Bind<int>(null!));
        Should.Throw<ArgumentNullException>(() => ok.Match(null!, e => 0));
        Should.Throw<ArgumentNullException>(() => ok.Match(v => 0, null!));
        Should.Throw<ArgumentNullException>(() => ok.Switch(null!, e => { }));
        Should.Throw<ArgumentNullException>(() => ok.Switch(v => { }, null!));
    }

    private sealed class CustomException : Exception
    {
        public CustomException()
            : base(" ")
        {
        }
    }
}
