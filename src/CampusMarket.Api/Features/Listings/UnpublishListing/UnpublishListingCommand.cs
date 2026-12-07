namespace CampusMarket.Api.Features.Listings.UnpublishListing;

public sealed record UnpublishListingCommand(Guid ListingId, Guid SellerId);
