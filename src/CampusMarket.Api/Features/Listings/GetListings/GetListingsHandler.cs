using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.GetListings;

public sealed class GetListingsHandler
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;

    private readonly IListingRepository _listings;

    public GetListingsHandler(IListingRepository listings) => _listings = listings;

    public async Task<PagedListingsResult> HandleAsync(GetListingsQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? DefaultPage : query.Page;
        var pageSize = query.PageSize < 1 ? DefaultPageSize : query.PageSize;

        var all = await _listings.GetAllAsync(cancellationToken);

        // UC5 — buyers only see Active listings.
        var filtered = all
            .Where(l => l.Status == ListingStatus.Active)
            .Where(l => query.Category is null || l.Category == query.Category)
            .Where(l => query.MinPrice is null || l.AskingPrice.Amount >= query.MinPrice)
            .Where(l => query.MaxPrice is null || l.AskingPrice.Amount <= query.MaxPrice)
            .OrderBy(l => l.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedListingsResult(items, page, pageSize, filtered.Count);
    }
}
