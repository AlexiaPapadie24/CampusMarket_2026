using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.CreateListing;

/// <summary>Body returned by POST /api/v1/listings (201 Created).</summary>
public sealed record CreateListingResponse(
    Guid Id,
    Guid SellerId,
    string Title,
    Category Category,
    Condition Condition,
    decimal AskingPrice,
    decimal OriginalPrice,
    int AgeInMonths,
    ListingStatus Status,
    int Version)
{
    public static CreateListingResponse FromDomain(Listing listing) => new(
        listing.Id,
        listing.SellerId,
        listing.Title,
        listing.Category,
        listing.Condition,
        listing.AskingPrice.Amount,
        listing.OriginalPrice.Amount,
        listing.AgeInMonths,
        listing.Status,
        listing.Version);
}
