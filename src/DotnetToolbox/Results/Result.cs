namespace DotnetToolbox.Results;

/// <summary>Creates <see cref="Result{T}"/> values.</summary>
public static class Result
{
    /// <summary>Creates a successful result.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>A result whose <see cref="Result{T}.IsSuccess"/> is <see langword="true"/>.</returns>
    public static Result<T> Ok<T>(T value) => Result<T>.Success(value);

    /// <summary>Creates a failed result.</summary>
    /// <typeparam name="T">The value type the caller expected.</typeparam>
    /// <param name="error">A message that explains the failure.</param>
    /// <returns>A result whose <see cref="Result{T}.IsFailure"/> is <see langword="true"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="error"/> is <see langword="null"/>, empty or white space.</exception>
    public static Result<T> Fail<T>(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return Result<T>.Failure(error);
    }

    /// <summary>Runs <paramref name="operation"/> and turns an exception into a failed result.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="operation">The code to run.</param>
    /// <returns>
    /// A successful result with the return value, or a failed result with the exception message.
    /// Use this at boundaries (parsing input, calling a library that throws), not around every call.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    public static Result<T> Try<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            return Ok(operation());
        }
#pragma warning disable CA1031 // Catching every exception is the purpose of Try.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            return Fail<T>(string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message);
        }
    }
}
