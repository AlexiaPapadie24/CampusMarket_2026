namespace CampusMarket.Api.Features.Listings.CreateListing;

public static class CreateListingValidator
{
    public static IReadOnlyList<string> Validate(CreateListingCommand command)
        => ListingValidation.Validate(
            command.Title,
            command.Category,
            command.Condition,
            command.AskingPrice,
            command.OriginalPrice,
            command.AgeInMonths);
}
