using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

public sealed record GetListingsQuery(
    Category? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int Page,
    int PageSize,
    Guid? SellerId = null,
    string? Search = null,
    string? Sort = null);
