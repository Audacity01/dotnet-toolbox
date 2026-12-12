namespace DotnetToolbox.Helpers;

public class Result<T>
{
    public T? Value { get; }
    public string? Error { get; }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    internal Result(T? value, string? error, bool isSuccess)
    {
        Value = value;
        Error = error;
        IsSuccess = isSuccess;
    }

    public Result<TNew> Map<TNew>(Func<T, TNew> mapper)
    {
        return IsSuccess
            ? Result.Ok(mapper(Value!))
            : Result.Fail<TNew>(Error!);
    }

    public Result<TNew> Bind<TNew>(Func<T, Result<TNew>> binder)
    {
        return IsSuccess ? binder(Value!) : Result.Fail<TNew>(Error!);
    }

    public T? GetOrDefault(T? defaultValue = default)
    {
        return IsSuccess ? Value : defaultValue;
    }

    public void Match(Action<T> onSuccess, Action<string> onFailure)
    {
        if (IsSuccess)
        {
            onSuccess(Value!);
        }
        else
        {
            onFailure(Error!);
        }
    }
}

public static class Result
{
    public static Result<T> Ok<T>(T value) => new(value, null, true);

    public static Result<T> Fail<T>(string error) => new(default, error, false);

    public static Result<T> Try<T>(Func<T> action)
    {
        try
        {
            return Ok(action());
        }
        catch (Exception ex)
        {
            return Fail<T>(ex.Message);
        }
    }
}
