using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public sealed class GetListingByIdHandler : IQueryHandler<GetListingByIdQuery, ListingResponse>
{
    private readonly IListingRepository _listings;

    public GetListingByIdHandler(IListingRepository listings) => _listings = listings;

    public async Task<Result<ListingResponse>> HandleAsync(GetListingByIdQuery query, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(query.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<ListingResponse>.Failure(listing.Error!);

        return Result<ListingResponse>.Success(ListingResponse.FromDomain(listing.Value));
    }
}
