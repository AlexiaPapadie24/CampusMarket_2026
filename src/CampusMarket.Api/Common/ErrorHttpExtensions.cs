using Microsoft.AspNetCore.Http;

namespace CampusMarket.Api.Common;

/// <summary>
/// Single place where a <see cref="Result"/> becomes an HTTP response:
/// validation → 400, forbidden → 403, not found → 404, conflict → 409.
/// </summary>
public static class ErrorHttpExtensions
{
    public static IResult ToHttpResult(this Error error) => error.Type switch
    {
        ErrorType.Validation => Results.BadRequest(ToPayload(error)),
        ErrorType.Unauthorized => Results.Json(ToPayload(error), statusCode: StatusCodes.Status401Unauthorized),
        ErrorType.Forbidden => Results.Json(ToPayload(error), statusCode: StatusCodes.Status403Forbidden),
        ErrorType.NotFound => Results.NotFound(ToPayload(error)),
        ErrorType.Conflict => Results.Json(ToPayload(error), statusCode: StatusCodes.Status409Conflict),
        ErrorType.Unavailable => Results.Json(ToPayload(error), statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Results.BadRequest(ToPayload(error))
    };

    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult>? onSuccess = null)
        => result.IsSuccess
            ? onSuccess?.Invoke(result.Value) ?? Results.Ok(result.Value)
            : result.Error!.ToHttpResult();

    private static ErrorPayload ToPayload(Error error) => new(error.Code, error.Message);
}

/// <summary>Body returned for every error response.</summary>
public sealed record ErrorPayload(string Code, string Message);
