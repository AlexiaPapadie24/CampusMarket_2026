using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.CreateListing;

public sealed record CreateListingCommand(
    Guid SellerId,
    string Title,
    Category Category,
    Condition Condition,
    decimal OriginalPrice,
    decimal AskingPrice,
    int AgeInMonths);
