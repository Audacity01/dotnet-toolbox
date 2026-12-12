using System.Diagnostics.CodeAnalysis;

namespace DotnetToolbox.Resilience;

/// <summary>
/// Retries an asynchronous operation with exponential backoff and jitter.
/// </summary>
/// <remarks>
/// This is meant for small apps, tools and tests that want one dependency-free retry loop. For HTTP clients
/// and services, prefer Microsoft.Extensions.Http.Resilience or Microsoft.Extensions.Resilience, which add
/// circuit breakers, timeouts, hedging and telemetry.
/// </remarks>
public static class Retry
{
    /// <summary>Runs <paramref name="operation"/>, retrying failed attempts as configured.</summary>
    /// <typeparam name="T">The operation's result type.</typeparam>
    /// <param name="operation">The operation; it receives <paramref name="cancellationToken"/>.</param>
    /// <param name="options">The retry policy; <see langword="null"/> uses <see cref="RetryOptions.Default"/>.</param>
    /// <param name="cancellationToken">Stops further attempts and interrupts the delay between them.</param>
    /// <returns>The result of the first successful attempt.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    /// <remarks>
    /// When the last attempt fails, or an exception is not retryable, that exception propagates unchanged with its
    /// original stack trace: the retry decision runs in an exception filter, so the exception is never caught and rethrown.
    /// </remarks>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple public overloads with optional parameters",
        Justification = "The overloads differ only by delegate type (Task vs Task<T>), like Task.Run. New settings go into RetryOptions, not new parameters.")]
    public static async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        RetryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        options ??= RetryOptions.Default;

        for (var retryNumber = 1; ; retryNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return await operation(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (retryNumber <= options.MaxRetries && options.CanRetry(ex, cancellationToken))
            {
                var delay = options.GetDelay(retryNumber);
                options.OnRetry?.Invoke(new RetryAttempt(retryNumber, ex, delay));
                await Task.Delay(delay, options.TimeProvider, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Runs <paramref name="operation"/>, retrying failed attempts as configured.</summary>
    /// <param name="operation">The operation; it receives <paramref name="cancellationToken"/>.</param>
    /// <param name="options">The retry policy; <see langword="null"/> uses <see cref="RetryOptions.Default"/>.</param>
    /// <param name="cancellationToken">Stops further attempts and interrupts the delay between them.</param>
    /// <returns>A task that completes when an attempt succeeds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple public overloads with optional parameters",
        Justification = "The overloads differ only by delegate type (Task vs Task<T>), like Task.Run. New settings go into RetryOptions, not new parameters.")]
    public static Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        RetryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return ExecuteAsync(
            async token =>
            {
                await operation(token).ConfigureAwait(false);
                return true;
            },
            options,
            cancellationToken);
    }
}
