namespace CampusMarket.Api.Common;

/// <summary>
/// Outcome of an operation. Expected errors travel in <see cref="Error"/> so handlers
/// never throw for business failures.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public Error? Error { get; }

    public static Result Success() => new(true, null);

    public static Result Failure(Error error)
        => new(false, error ?? throw new ArgumentNullException(nameof(error)));
}

/// <summary>
/// Outcome of an operation that yields a value on success.
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(bool isSuccess, T? value, Error? error)
        : base(isSuccess, error)
        => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result does not carry a value.");

    public static Result<T> Success(T value) => new(true, value, null);

    public static new Result<T> Failure(Error error)
        => new(false, default, error ?? throw new ArgumentNullException(nameof(error)));
}
