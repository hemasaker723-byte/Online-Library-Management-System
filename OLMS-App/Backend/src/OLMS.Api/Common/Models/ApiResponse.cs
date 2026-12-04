namespace OLMS.Api.Common.Models;

public sealed record ServiceResult<T>(bool Ok, T? Data, string? Message, string? Reason, int StatusCode = 200)
{
    public static ServiceResult<T> Success(T data, string message = "Success", int statusCode = 200) =>
        new(true, data, message, null, statusCode);

    public static ServiceResult<T> Failure(string reason, int statusCode = 400) =>
        new(false, default, null, reason, statusCode);
}

public sealed record ApiErrorResponse(bool Ok, string Reason, IDictionary<string, string[]>? Errors = null);
