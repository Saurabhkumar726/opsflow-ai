namespace OpsFlow.Application.Common.Models;

public sealed class Result<T>
{
    public bool Succeeded { get; }
    public T? Value { get; }
    public string? ErrorMessage { get; }
    public string? ErrorCode { get; }
    public int StatusCode { get; }

    private Result(bool succeeded, T? value, string? errorMessage, string? errorCode, int statusCode)
    {
        Succeeded = succeeded;
        Value = value;
        ErrorMessage = errorMessage;
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public static Result<T> Success(T value, int statusCode = 200) =>
        new(true, value, null, null, statusCode);

    public static Result<T> Failure(string message, string code, int statusCode = 400) =>
        new(false, default, message, code, statusCode);
}
