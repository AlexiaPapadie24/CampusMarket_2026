namespace CampusMarket.Api.Features.Listings.ConfirmSale;

/// <summary>Body of POST /api/v1/listings/{id}/confirm-sale. The seller comes from the session cookie.</summary>
public sealed record ConfirmSaleRequest(decimal SoldPrice);
