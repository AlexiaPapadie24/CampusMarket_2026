namespace CampusMarket.Api.Features.Listings.ConfirmSale;

public sealed record ConfirmSaleCommand(Guid ListingId, Guid SellerId, decimal SoldPrice);
