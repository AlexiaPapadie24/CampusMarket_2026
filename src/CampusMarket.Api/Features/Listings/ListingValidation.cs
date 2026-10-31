using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings;

/// <summary>
/// Validation rules shared by CreateListing and UpdateListing, so both slices stay in sync.
/// The limits and messages mirror the domain invariants in <see cref="Listing"/>: the validator
/// only aggregates every problem at once, the domain remains the final authority.
/// </summary>
public static class ListingValidation
{
    public const int MinTitleLength = Listing.MinTitleLength;
    public const int MaxTitleLength = Listing.MaxTitleLength;
    public const int MaxAgeInMonths = Listing.MaxAgeInMonths;

    public static IReadOnlyList<string> Validate(
        string? title,
        Category category,
        Condition condition,
        decimal askingPrice,
        decimal originalPrice,
        int ageInMonths)
    {
        var errors = new List<string>();
        var trimmedTitle = title?.Trim();

        if (string.IsNullOrEmpty(trimmedTitle) ||
            trimmedTitle.Length < MinTitleLength ||
            trimmedTitle.Length > MaxTitleLength)
        {
            errors.Add($"Title must be between {MinTitleLength} and {MaxTitleLength} characters.");
        }

        if (!Enum.IsDefined(category))
            errors.Add("Category is invalid.");

        if (!Enum.IsDefined(condition))
            errors.Add("Condition is invalid.");

        if (askingPrice <= 0)
            errors.Add("Asking price must be greater than zero.");

        if (originalPrice <= 0)
            errors.Add("Original price must be greater than zero.");

        if (ageInMonths < 0 || ageInMonths > MaxAgeInMonths)
            errors.Add($"Age must be between 0 and {MaxAgeInMonths} months.");

        return errors;
    }
}
