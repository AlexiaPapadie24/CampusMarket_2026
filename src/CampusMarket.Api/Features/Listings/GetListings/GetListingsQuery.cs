using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

public sealed record GetListingsQuery(
    Category? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int Page,
    int PageSize);

/// <summary>Paged result envelope returned by GET /api/listings.</summary>
public sealed record PagedListingsResult(
    IReadOnlyList<Listing> Items,
    int Page,
    int PageSize,
    int TotalCount);
