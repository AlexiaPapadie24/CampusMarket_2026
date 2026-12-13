using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public sealed record UpdateListingCommand(
    Guid ListingId,
    Guid SellerId,
    string Title,
    Category Category,
    Condition Condition,
    decimal AskingPrice,
    decimal OriginalPrice,
    int AgeInMonths);
