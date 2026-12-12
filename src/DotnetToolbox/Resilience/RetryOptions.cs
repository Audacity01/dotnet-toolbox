namespace DotnetToolbox.Resilience;

/// <summary>Configures <see cref="Retry"/>. Instances are immutable once created.</summary>
public sealed class RetryOptions
{
    private readonly int _maxRetries = 3;
    private readonly TimeSpan _baseDelay = TimeSpan.FromMilliseconds(200);
    private readonly TimeSpan _maxDelay = TimeSpan.FromSeconds(30);
    private readonly TimeProvider _timeProvider = TimeProvider.System;

    // Task.Delay rejects anything above uint.MaxValue - 1 milliseconds.
    private static readonly TimeSpan LongestDelay = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    /// <summary>Gets the options used when none are passed: 3 retries, 200 ms base delay, 30 s cap, jitter on.</summary>
    public static RetryOptions Default { get; } = new();

    /// <summary>Gets the number of retries after the first attempt. 0 disables retrying. The default is 3.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public int MaxRetries
    {
        get => _maxRetries;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxRetries = value;
        }
    }

    /// <summary>Gets the delay before the first retry; each later retry doubles it. The default is 200 ms.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public TimeSpan BaseDelay
    {
        get => _baseDelay;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);
            _baseDelay = value;
        }
    }

    /// <summary>Gets the upper bound for any single delay. The default is 30 seconds.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or longer than <see cref="Task.Delay(TimeSpan)"/> supports (about 49 days).</exception>
    public TimeSpan MaxDelay
    {
        get => _maxDelay;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, LongestDelay);
            _maxDelay = value;
        }
    }

    /// <summary>
    /// Gets a value indicating whether each delay is a random value between zero and the exponential delay
    /// ("full jitter"), so many clients that failed together do not retry together. The default is <see langword="true"/>.
    /// </summary>
    public bool UseJitter { get; init; } = true;

    /// <summary>
    /// Gets a filter that decides which exceptions are worth retrying; <see langword="null"/> retries every exception.
    /// Cancellation of the caller's token is never retried. If the filter itself throws, the original exception propagates.
    /// </summary>
    public Func<Exception, bool>? ShouldRetry { get; init; }

    /// <summary>
    /// Gets a callback invoked before each delay, for logging or metrics. If it throws, that exception propagates
    /// and no further attempts are made.
    /// </summary>
    public Action<RetryAttempt>? OnRetry { get; init; }

    /// <summary>Gets the clock used for delays; inject a fake one in tests. The default is <see cref="TimeProvider.System"/>.</summary>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public TimeProvider TimeProvider
    {
        get => _timeProvider;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _timeProvider = value;
        }
    }

    internal bool CanRetry(Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        return ShouldRetry?.Invoke(exception) ?? true;
    }

    internal TimeSpan GetDelay(int retryNumber)
    {
        if (_baseDelay == TimeSpan.Zero || _maxDelay == TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        // Double arithmetic cannot overflow here; the exponent is clamped so the value stays finite.
        var exponential = _baseDelay.Ticks * Math.Pow(2, Math.Min(retryNumber - 1, 62));
        if (exponential >= _maxDelay.Ticks && !UseJitter)
        {
            return _maxDelay;
        }

        var capped = Math.Min(exponential, _maxDelay.Ticks);
        var ticks = UseJitter ? capped * Random.Shared.NextDouble() : capped;
        return TimeSpan.FromTicks((long)ticks);
    }
}
