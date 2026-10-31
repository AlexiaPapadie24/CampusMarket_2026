using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

/// <summary>Body returned by PUT /api/v1/listings/{id} (200 OK).</summary>
public sealed record UpdateListingResponse(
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
    public static UpdateListingResponse FromDomain(Listing listing) => new(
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
