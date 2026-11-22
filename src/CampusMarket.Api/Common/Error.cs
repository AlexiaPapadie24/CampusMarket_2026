namespace CampusMarket.Api.Common;

/// <summary>
/// Kind of expected failure. It is mapped to the HTTP status code by
/// <see cref="ErrorHttpExtensions.ToHttpResult(Error)"/>.
/// </summary>
public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Unavailable
}

/// <summary>
/// Expected error. The <see cref="Code"/> follows the <c>Entity.Reason</c> convention
/// (for example <c>Listing.NotDraft</c>), which is what clients assert on.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Message)
{
    public static Error Validation(string message, string code = "Validation.Invalid")
        => new(ErrorType.Validation, code, message);

    public static Error Forbidden(string code, string message)
        => new(ErrorType.Forbidden, code, message);

    public static Error Unauthorized(string code, string message)
        => new(ErrorType.Unauthorized, code, message);

    public static Error NotFound(string code, string message)
        => new(ErrorType.NotFound, code, message);

    public static Error Conflict(string code, string message)
        => new(ErrorType.Conflict, code, message);

    public static Error Unavailable(string code, string message)
        => new(ErrorType.Unavailable, code, message);
}
