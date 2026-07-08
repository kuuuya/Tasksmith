namespace Tasksmith.Application.Common;

public sealed record Error(string Code, string Message)
{
    public const string NotFoundCode = "NotFound";
    public const string ConflictCode = "Conflict";
    public const string ForbiddenCode = "Forbidden";
    public const string UnauthorizedCode = "Unauthorized";

    public static Error NotFound(string message) => new(NotFoundCode, message);
    public static Error Conflict(string message) => new(ConflictCode, message);
    public static Error Forbidden(string message) => new(ForbiddenCode, message);
    public static Error Unauthorized(string message) => new(UnauthorizedCode, message);
}

public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(Error error) => new(default, false, error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access Value of a failed result.");
}
