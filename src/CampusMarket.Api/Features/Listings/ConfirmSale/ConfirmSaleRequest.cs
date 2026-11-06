namespace CampusMarket.Api.Features.Listings.ConfirmSale;

/// <summary>Body of POST /api/v1/listings/{id}/confirm-sale. No authentication in scope, so the seller id travels in the body.</summary>
public sealed record ConfirmSaleRequest(Guid SellerId, decimal SoldPrice);
