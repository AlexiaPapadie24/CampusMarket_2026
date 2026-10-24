using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public sealed class GetListingByIdHandler : IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>
{
    private readonly IListingRepository _listings;

    public GetListingByIdHandler(IListingRepository listings) => _listings = listings;

    public async Task<Result<GetListingByIdResponse>> HandleAsync(GetListingByIdQuery query, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(query.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<GetListingByIdResponse>.Failure(listing.Error!);

        return Result<GetListingByIdResponse>.Success(GetListingByIdResponse.FromDomain(listing.Value));
    }
}
