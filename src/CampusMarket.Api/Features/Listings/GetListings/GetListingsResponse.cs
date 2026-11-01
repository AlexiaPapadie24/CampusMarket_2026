using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

/// <summary>Body returned by GET /api/v1/listings (200 OK): one page of listings.</summary>
public sealed record GetListingsResponse(
    IReadOnlyList<ListingSummary> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>Short form of a listing, enough for a list view.</summary>
public sealed record ListingSummary(
    Guid Id,
    string Title,
    Category Category,
    Condition Condition,
    decimal AskingPrice,
    ListingStatus Status)
{
    public static ListingSummary FromDomain(Listing listing) => new(
        listing.Id,
        listing.Title,
        listing.Category,
        listing.Condition,
        listing.AskingPrice.Amount,
        listing.Status);
}
