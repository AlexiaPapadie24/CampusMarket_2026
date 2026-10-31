using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

/// <summary>
/// Query string of GET /api/v1/listings, bound with [AsParameters].
/// Example: /api/v1/listings?category=Laptops&amp;minPrice=100&amp;maxPrice=2000&amp;page=1&amp;pageSize=20
/// </summary>
public sealed record GetListingsRequest(
    Category? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int? Page,
    int? PageSize);
