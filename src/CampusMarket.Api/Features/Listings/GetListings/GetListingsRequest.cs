using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

/// <summary>
/// Query string of GET /api/v1/listings, bound with [AsParameters].
/// Example: /api/v1/listings?category=Laptops&amp;minPrice=100&amp;maxPrice=2000&amp;search=thinkpad&amp;sort=price&amp;page=1&amp;pageSize=20
/// With sellerId the signed-in seller sees all of their own listings (Draft, Active, Reserved, Sold); for anyone else it is 401/403.
/// search: part of the title (case does not matter). sort: title (default), price, price-desc or discount.
/// </summary>
public sealed record GetListingsRequest(
    Category? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int? Page,
    int? PageSize,
    Guid? SellerId,
    string? Search,
    string? Sort);
