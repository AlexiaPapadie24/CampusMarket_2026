using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public sealed class GetListingByIdHandler
{
    private readonly IListingRepository _listings;

    public GetListingByIdHandler(IListingRepository listings) => _listings = listings;

    public Task<Result<Listing>> HandleAsync(GetListingByIdQuery query, CancellationToken cancellationToken = default)
        => _listings.GetByIdAsync(query.ListingId, cancellationToken);
}
