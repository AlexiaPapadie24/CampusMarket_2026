using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Features.Listings.GetListings;

public sealed class GetListingsHandler : IQueryHandler<GetListingsQuery, GetListingsResponse>
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly IListingRepository _listings;

    public GetListingsHandler(IListingRepository listings) => _listings = listings;

    public async Task<Result<GetListingsResponse>> HandleAsync(GetListingsQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? DefaultPage : query.Page;
        var pageSize = query.PageSize < 1
            ? DefaultPageSize
            : Math.Min(query.PageSize, MaxPageSize);

        var all = await _listings.GetAllAsync(cancellationToken);

        // UC5 — buyers only see Active listings.
        // With a SellerId the seller sees all of their own listings, whatever the status.
        var filtered = all
            .Where(l => query.SellerId is null
                ? l.Status == ListingStatus.Active
                : l.SellerId == query.SellerId)
            .Where(l => query.Category is null || l.Category == query.Category)
            .Where(l => query.MinPrice is null || l.AskingPrice.Amount >= query.MinPrice)
            .Where(l => query.MaxPrice is null || l.AskingPrice.Amount <= query.MaxPrice)
            .OrderBy(l => l.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ListingSummary.FromDomain)
            .ToList();

        return Result<GetListingsResponse>.Success(
            new GetListingsResponse(items, page, pageSize, filtered.Count));
    }
}
