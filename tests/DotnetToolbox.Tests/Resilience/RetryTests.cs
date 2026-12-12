using System.Runtime.CompilerServices;
using DotnetToolbox.Resilience;
using Microsoft.Extensions.Time.Testing;

namespace DotnetToolbox.Tests.Resilience;

public class RetryTests
{
    private readonly FakeTimeProvider _clock = new();
    private readonly List<RetryAttempt> _attempts = [];

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_the_first_successful_result()
    {
        var calls = 0;

        var result = await Retry.ExecuteAsync(_ => Task.FromResult(++calls), Options(), TestToken);

        result.ShouldBe(1);
        _attempts.ShouldBeEmpty();
    }

    [Fact]
    public async Task Retries_transient_failures_until_an_attempt_succeeds()
    {
        var calls = 0;
        Task<string> Flaky(CancellationToken _) =>
            ++calls < 3 ? throw new TimeoutException($"attempt {calls}") : Task.FromResult("done");

        var result = await DriveAsync(Retry.ExecuteAsync(Flaky, Options(), TestToken));

        result.ShouldBe("done");
        calls.ShouldBe(3);
        _attempts.Select(a => a.RetryNumber).ShouldBe([1, 2]);
        _attempts.Select(a => a.Exception.Message).ShouldBe(["attempt 1", "attempt 2"]);
    }

    [Fact]
    public async Task Rethrows_the_last_exception_unchanged_when_retries_run_out()
    {
        var thrown = new List<Exception>();
        var calls = 0;
        Task<int> AlwaysFails(CancellationToken _)
        {
            calls++;
            var ex = new InvalidOperationException($"failure {calls}");
            thrown.Add(ex);
            return ThrowFrom(ex);
        }

        var task = DriveAsync(Retry.ExecuteAsync(AlwaysFails, Options(maxRetries: 2), TestToken));
        var caught = await Should.ThrowAsync<InvalidOperationException>(task);

        calls.ShouldBe(3);
        caught.ShouldBeSameAs(thrown[^1]);
        caught.StackTrace.ShouldNotBeNull().ShouldContain(nameof(ThrowFrom));
    }

    [Fact]
    public async Task Does_not_retry_exceptions_the_filter_rejects()
    {
        var calls = 0;
        var options = new RetryOptions
        {
            TimeProvider = _clock,
            ShouldRetry = ex => ex is TimeoutException,
            OnRetry = _attempts.Add,
        };

        await Should.ThrowAsync<ArgumentException>(
            Retry.ExecuteAsync<int>(_ => { calls++; throw new ArgumentException("bad input"); }, options, TestToken));

        calls.ShouldBe(1);
    }

    [Fact]
    public async Task An_exception_from_OnRetry_stops_retrying()
    {
        var calls = 0;
        var options = new RetryOptions
        {
            TimeProvider = _clock,
            OnRetry = _ => throw new InvalidOperationException("logger failed"),
        };

        var caught = await Should.ThrowAsync<InvalidOperationException>(
            Retry.ExecuteAsync<int>(_ => { calls++; throw new TimeoutException(); }, options, TestToken));

        caught.Message.ShouldBe("logger failed");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Zero_retries_runs_the_operation_once()
    {
        var calls = 0;

        await Should.ThrowAsync<TimeoutException>(
            Retry.ExecuteAsync<int>(_ => { calls++; throw new TimeoutException(); }, Options(maxRetries: 0), TestToken));

        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Delays_double_up_to_the_cap_without_jitter()
    {
        var options = Options(maxRetries: 6, baseDelay: TimeSpan.FromMilliseconds(100), maxDelay: TimeSpan.FromSeconds(1));

        await Should.ThrowAsync<TimeoutException>(
            DriveAsync(Retry.ExecuteAsync<int>(_ => throw new TimeoutException(), options, TestToken)));

        _attempts.Select(a => a.Delay.TotalMilliseconds).ShouldBe([100, 200, 400, 800, 1000, 1000]);
    }

    [Fact]
    public async Task Jittered_delays_stay_between_zero_and_the_exponential_delay()
    {
        var options = new RetryOptions
        {
            MaxRetries = 8,
            BaseDelay = TimeSpan.FromMilliseconds(100),
            MaxDelay = TimeSpan.FromSeconds(2),
            TimeProvider = _clock,
            OnRetry = _attempts.Add,
        };
        options.UseJitter.ShouldBeTrue();

        await Should.ThrowAsync<TimeoutException>(
            DriveAsync(Retry.ExecuteAsync<int>(_ => throw new TimeoutException(), options, TestToken)));

        _attempts.Count.ShouldBe(8);
        foreach (var attempt in _attempts)
        {
            var ceiling = Math.Min(100 * Math.Pow(2, attempt.RetryNumber - 1), 2000);
            attempt.Delay.TotalMilliseconds.ShouldBeInRange(0, ceiling);
        }
    }

    [Fact]
    public async Task Zero_base_delay_retries_immediately()
    {
        var calls = 0;
        var options = Options(maxRetries: 2000, baseDelay: TimeSpan.Zero);

        var result = await Retry.ExecuteAsync(
            _ => ++calls <= 1500 ? throw new TimeoutException() : Task.FromResult(calls),
            options,
            TestToken);

        result.ShouldBe(1501);
        _attempts.ShouldAllBe(a => a.Delay == TimeSpan.Zero);
    }

    [Fact]
    public async Task Waits_on_the_injected_clock()
    {
        var calls = 0;
        var options = Options(baseDelay: TimeSpan.FromSeconds(10), maxDelay: TimeSpan.FromSeconds(10));

        var task = Retry.ExecuteAsync(
            _ => ++calls == 1 ? throw new TimeoutException() : Task.FromResult("second try"),
            options,
            TestToken);

        _clock.Advance(TimeSpan.FromSeconds(9));
        await Task.Delay(50, TestToken);
        task.IsCompleted.ShouldBeFalse();

        _clock.Advance(TimeSpan.FromSeconds(1));
        (await task.WaitAsync(TimeSpan.FromSeconds(10), TestToken)).ShouldBe("second try");
    }

    [Fact]
    public async Task Cancellation_before_the_first_attempt_skips_the_operation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var calls = 0;

        await Should.ThrowAsync<OperationCanceledException>(
            Retry.ExecuteAsync(_ => Task.FromResult(++calls), Options(), cts.Token));

        calls.ShouldBe(0);
    }

    [Fact]
    public async Task Cancellation_during_a_delay_stops_retrying()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        var calls = 0;

        var task = Retry.ExecuteAsync<int>(_ => { calls++; throw new TimeoutException(); }, Options(), cts.Token);
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(task);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Cancellation_observed_by_the_operation_is_not_retried()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        var calls = 0;

        var task = Retry.ExecuteAsync<int>(
            token =>
            {
                calls++;
                cts.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.FromResult(0);
            },
            Options(),
            cts.Token);

        await Should.ThrowAsync<OperationCanceledException>(task);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task OperationCanceledException_without_caller_cancellation_is_retried()
    {
        var calls = 0;

        var result = await DriveAsync(Retry.ExecuteAsync(
            _ => ++calls == 1 ? throw new TaskCanceledException("HttpClient timeout") : Task.FromResult(calls),
            Options(),
            TestToken));

        result.ShouldBe(2);
    }

    [Fact]
    public async Task Non_generic_overload_retries_too()
    {
        var calls = 0;

        await DriveAsync(Retry.ExecuteAsync(
            async _ =>
            {
                await Task.Yield();
                if (++calls < 2)
                {
                    throw new TimeoutException();
                }
            },
            Options(),
            TestToken));

        calls.ShouldBe(2);
    }

    [Fact]
    public async Task Default_options_are_used_when_none_are_passed()
    {
        RetryOptions.Default.MaxRetries.ShouldBe(3);
        RetryOptions.Default.BaseDelay.ShouldBe(TimeSpan.FromMilliseconds(200));
        RetryOptions.Default.MaxDelay.ShouldBe(TimeSpan.FromSeconds(30));
        RetryOptions.Default.UseJitter.ShouldBeTrue();
        RetryOptions.Default.TimeProvider.ShouldBeSameAs(TimeProvider.System);

        (await Retry.ExecuteAsync(_ => Task.FromResult(7), cancellationToken: TestToken)).ShouldBe(7);
        await Retry.ExecuteAsync(_ => Task.CompletedTask, cancellationToken: TestToken);
    }

    [Fact]
    public void Invalid_options_are_rejected_when_set()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new RetryOptions { MaxRetries = -1 });
        Should.Throw<ArgumentOutOfRangeException>(() => new RetryOptions { BaseDelay = TimeSpan.FromTicks(-1) });
        Should.Throw<ArgumentOutOfRangeException>(() => new RetryOptions { MaxDelay = TimeSpan.FromTicks(-1) });
        Should.Throw<ArgumentOutOfRangeException>(() => new RetryOptions { MaxDelay = TimeSpan.FromDays(60) });
        Should.Throw<ArgumentNullException>(() => new RetryOptions { TimeProvider = null! });
    }

    [Fact]
    public async Task Null_operations_are_rejected()
    {
        await Should.ThrowAsync<ArgumentNullException>(Retry.ExecuteAsync<int>(null!, cancellationToken: TestToken));
        Should.Throw<ArgumentNullException>(() => Retry.ExecuteAsync(null!, cancellationToken: TestToken));
    }

    private RetryOptions Options(int maxRetries = 3, TimeSpan? baseDelay = null, TimeSpan? maxDelay = null) => new()
    {
        MaxRetries = maxRetries,
        BaseDelay = baseDelay ?? TimeSpan.FromMilliseconds(100),
        MaxDelay = maxDelay ?? TimeSpan.FromSeconds(5),
        UseJitter = false,
        TimeProvider = _clock,
        OnRetry = _attempts.Add,
    };

    // Moves the fake clock forward until the retry loop finishes, so tests never wait for real time.
    private async Task<T> DriveAsync<T>(Task<T> task)
    {
        await DriveAsync((Task)task);
        return await task;
    }

    private async Task DriveAsync(Task task)
    {
        while (!task.IsCompleted)
        {
            _clock.Advance(TimeSpan.FromSeconds(1)); // longer than any delay these tests configure
            await Task.Delay(1, TestToken);
        }

        await task;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Task<int> ThrowFrom(Exception ex) => throw ex;
}
