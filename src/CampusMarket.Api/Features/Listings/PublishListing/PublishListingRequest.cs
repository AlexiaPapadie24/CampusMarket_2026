namespace CampusMarket.Api.Features.Listings.PublishListing;

/// <summary>Body of POST /api/v1/listings/{id}/publish. No authentication in scope, so the seller id travels in the body.</summary>
public sealed record PublishListingRequest(Guid SellerId);
