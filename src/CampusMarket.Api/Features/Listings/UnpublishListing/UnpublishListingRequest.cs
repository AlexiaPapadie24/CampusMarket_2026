namespace CampusMarket.Api.Features.Listings.UnpublishListing;

/// <summary>Body of POST /api/v1/listings/{id}/unpublish. No authentication in scope, so the seller id travels in the body.</summary>
public sealed record UnpublishListingRequest(Guid SellerId);
