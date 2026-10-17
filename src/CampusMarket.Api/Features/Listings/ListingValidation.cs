using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings;

/// <summary>
/// Validation rules shared by CreateListing and UpdateListing, so both slices stay in sync.
/// </summary>
public static class ListingValidation
{
    public const int MaxTitleLength = 200;
    public const int MaxAgeInMonths = 1200;

    public static IReadOnlyList<string> Validate(
        string? title,
        Category category,
        Condition condition,
        decimal askingPrice,
        decimal originalPrice,
        int ageInMonths)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(title))
            errors.Add("Title is required.");
        else if (title.Trim().Length > MaxTitleLength)
            errors.Add($"Title must be at most {MaxTitleLength} characters.");

        if (!Enum.IsDefined(category))
            errors.Add("Category is not valid.");

        if (!Enum.IsDefined(condition))
            errors.Add("Condition is not valid.");

        if (askingPrice < 0)
            errors.Add("AskingPrice cannot be negative.");

        if (originalPrice <= 0)
            errors.Add("OriginalPrice must be greater than zero.");

        if (ageInMonths < 0)
            errors.Add("AgeInMonths cannot be negative.");
        else if (ageInMonths > MaxAgeInMonths)
            errors.Add($"AgeInMonths must be at most {MaxAgeInMonths}.");

        return errors;
    }
}
