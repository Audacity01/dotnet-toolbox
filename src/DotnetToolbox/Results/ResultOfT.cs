using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace DotnetToolbox.Results;

/// <summary>
/// The outcome of an operation that can fail in an expected way: either a value or an error message.
/// Create instances with <see cref="Result.Ok{T}(T)"/>, <see cref="Result.Fail{T}(string)"/> or <see cref="Result.Try{T}(Func{T})"/>.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class Result<T>
{
    private readonly T _value;

    private Result(bool isSuccess, T value, string? error)
    {
        IsSuccess = isSuccess;
        _value = value;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    /// <summary>Gets a value indicating whether the operation failed.</summary>
    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => !IsSuccess;

    /// <summary>Gets the error message of a failed result, or <see langword="null"/> for a successful one.</summary>
    public string? Error { get; }

    /// <summary>Gets the value of a successful result.</summary>
    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public T Value => IsSuccess
        ? _value
        : throw new InvalidOperationException($"A failed result has no value. Error: {Error}");

    /// <summary>Transforms the value of a successful result; a failure passes through unchanged.</summary>
    /// <typeparam name="TResult">The new value type.</typeparam>
    /// <param name="mapper">The transformation, called only on success.</param>
    /// <returns>The mapped result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    public Result<TResult> Map<TResult>(Func<T, TResult> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return IsSuccess ? Result.Ok(mapper(_value)) : Result<TResult>.Failure(Error);
    }

    /// <summary>Chains an operation that can itself fail; a failure passes through unchanged.</summary>
    /// <typeparam name="TResult">The new value type.</typeparam>
    /// <param name="binder">The next operation, called only on success.</param>
    /// <returns>The result of <paramref name="binder"/>, or this failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="binder"/> is <see langword="null"/>.</exception>
    public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        return IsSuccess ? binder(_value) : Result<TResult>.Failure(Error);
    }

    /// <summary>Produces a value from either outcome.</summary>
    /// <typeparam name="TResult">The type both branches return.</typeparam>
    /// <param name="onSuccess">Called with the value on success.</param>
    /// <param name="onFailure">Called with the error message on failure.</param>
    /// <returns>The return value of the branch that ran.</returns>
    /// <exception cref="ArgumentNullException">A delegate is <see langword="null"/>.</exception>
    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<string, TResult> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess(_value) : onFailure(Error);
    }

    /// <summary>Runs one of two actions depending on the outcome.</summary>
    /// <param name="onSuccess">Called with the value on success.</param>
    /// <param name="onFailure">Called with the error message on failure.</param>
    /// <exception cref="ArgumentNullException">A delegate is <see langword="null"/>.</exception>
    public void Switch(Action<T> onSuccess, Action<string> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        if (IsSuccess)
        {
            onSuccess(_value);
        }
        else
        {
            onFailure(Error);
        }
    }

    /// <summary>Gets the value of a successful result, or <paramref name="defaultValue"/> for a failure.</summary>
    /// <param name="defaultValue">The fallback value.</param>
    /// <returns>The value or the fallback.</returns>
    public T GetValueOrDefault(T defaultValue) => IsSuccess ? _value : defaultValue;

    /// <summary>Gets the value without throwing.</summary>
    /// <param name="value">The value when the result is a success; otherwise the default of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> for a successful result.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        value = _value;
        return IsSuccess;
    }

    // Factories live on the non-generic Result class (CA1000); these are the building blocks.
    internal static Result<T> Success(T value) => new(isSuccess: true, value, error: null);

    internal static Result<T> Failure(string error) => new(isSuccess: false, default!, error);

    /// <summary>Returns <c>Ok(value)</c> or <c>Fail(error)</c>, for logs and the debugger.</summary>
    /// <returns>A short description of the result.</returns>
    public override string ToString() => IsSuccess ? $"Ok({_value})" : $"Fail({Error})";
}
