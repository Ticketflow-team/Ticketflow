namespace TicketFlow.Domain.Common;

/// <summary>
/// Represents the outcome of a domain or application operation without control-flow exceptions.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, string? errorCode, string? error)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? ErrorCode { get; }
    public string? Error { get; }

    public static Result Ok() => new(true, null, null);
    public static Result Fail(string errorCode, string error) => new(false, errorCode, error);
    public static Result<T> Ok<T>(T value) => new(value, true, null, null);
    public static Result<T> Fail<T>(string errorCode, string error) => new(default, false, errorCode, error);
}

public sealed class Result<T> : Result
{
    internal Result(T? value, bool isSuccess, string? errorCode, string? error)
        : base(isSuccess, errorCode, error)
    {
        Value = value;
    }

    public T? Value { get; }
}
