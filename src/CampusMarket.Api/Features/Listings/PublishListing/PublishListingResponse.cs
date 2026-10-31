using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.PublishListing;

/// <summary>Body returned by POST /api/v1/listings/{id}/publish (200 OK).</summary>
public sealed record PublishListingResponse(
    Guid Id,
    Guid SellerId,
    string Title,
    Category Category,
    Condition Condition,
    decimal AskingPrice,
    decimal OriginalPrice,
    int AgeInMonths,
    ListingStatus Status,
    decimal? SoldPrice,
    int Version)
{
    public static PublishListingResponse FromDomain(Listing listing) => new(
        listing.Id,
        listing.SellerId,
        listing.Title,
        listing.Category,
        listing.Condition,
        listing.AskingPrice.Amount,
        listing.OriginalPrice.Amount,
        listing.AgeInMonths,
        listing.Status,
        listing.SoldPrice?.Amount,
        listing.Version);
}
