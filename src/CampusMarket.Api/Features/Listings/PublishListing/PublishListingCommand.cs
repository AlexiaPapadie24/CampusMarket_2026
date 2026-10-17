namespace CampusMarket.Api.Features.Listings.PublishListing;

public sealed record PublishListingCommand(Guid ListingId, Guid SellerId);
