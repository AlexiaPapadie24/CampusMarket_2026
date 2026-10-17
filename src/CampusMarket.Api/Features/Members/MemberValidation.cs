using System.Text.RegularExpressions;

namespace CampusMarket.Api.Features.Members;

/// <summary>
/// Validation rules shared by CreateMember and UpdateMember, so both slices stay in sync.
/// </summary>
public static partial class MemberValidation
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 254;

    public static IReadOnlyList<string> Validate(string? name, string? email)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(name))
            errors.Add("Name is required.");
        else if (name.Trim().Length > MaxNameLength)
            errors.Add($"Name must be at most {MaxNameLength} characters.");

        if (string.IsNullOrWhiteSpace(email))
            errors.Add("Email is required.");
        else if (email.Trim().Length > MaxEmailLength)
            errors.Add($"Email must be at most {MaxEmailLength} characters.");
        else if (!EmailPattern().IsMatch(email.Trim()))
            errors.Add("Email is not a valid email address.");

        return errors;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
