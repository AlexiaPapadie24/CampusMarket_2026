namespace CampusMarket.Api.Features.Listings.UpdateListing;

public static class UpdateListingValidator
{
    /// <summary>Reuses the exact same rules as CreateListing through <see cref="ListingValidation"/>.</summary>
    public static IReadOnlyList<string> Validate(UpdateListingCommand command)
        => ListingValidation.Validate(
            command.Title,
            command.Category,
            command.Condition,
            command.AskingPrice,
            command.OriginalPrice,
            command.AgeInMonths);
}
