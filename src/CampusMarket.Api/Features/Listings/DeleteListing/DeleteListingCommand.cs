namespace CampusMarket.Api.Features.Listings.DeleteListing;

public sealed record DeleteListingCommand(Guid ListingId, Guid SellerId);
