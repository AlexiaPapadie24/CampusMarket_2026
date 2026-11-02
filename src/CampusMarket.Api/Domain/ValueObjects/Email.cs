using System.Text.RegularExpressions;
using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain.ValueObjects;

public sealed partial record Email
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex GetEmailRegex();

    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string? raw)
    {
        var value = raw?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(value))
            return Result<Email>.Failure(Error.Validation("Email is required.", "Email.Empty"));
        if (value.Length > 254)
            return Result<Email>.Failure(Error.Validation("Email is too long.", "Email.TooLong"));
        if (!GetEmailRegex().IsMatch(value))
            return Result<Email>.Failure(Error.Validation("Email format is invalid.", "Email.Invalid"));

        return Result<Email>.Success(new Email(value));
    }

    public override string ToString() => Value;
}
