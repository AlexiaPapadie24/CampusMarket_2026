using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.UnpublishListing;

/// <summary>
/// Body returned by POST /api/v1/listings/{id}/unpublish (200 OK).
/// Short on purpose: the seller's page reloads the listing anyway, it only needs the new status and Version.
/// </summary>
public sealed record UnpublishListingResponse(
    Guid Id,
    ListingStatus Status,
    int Version)
{
    public static UnpublishListingResponse FromDomain(Listing listing) => new(
        listing.Id,
        listing.Status,
        listing.Version);
}
