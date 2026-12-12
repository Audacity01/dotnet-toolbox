namespace DotnetToolbox.Resilience;

/// <summary>Describes a retry that is about to happen; passed to <see cref="RetryOptions.OnRetry"/>.</summary>
/// <param name="RetryNumber">1 for the first retry, 2 for the second, and so on.</param>
/// <param name="Exception">The exception from the attempt that just failed.</param>
/// <param name="Delay">How long <see cref="Retry"/> waits before the next attempt.</param>
public readonly record struct RetryAttempt(int RetryNumber, Exception Exception, TimeSpan Delay);
