using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings;

/// <summary>
/// The full view of one listing, returned by GET /listings/{id}, POST /listings/{id}/publish
/// and POST /listings/{id}/confirm-sale (200 OK). One shared record instead of three identical copies.
/// </summary>
public sealed record ListingResponse(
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
    public static ListingResponse FromDomain(Listing listing) => new(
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
