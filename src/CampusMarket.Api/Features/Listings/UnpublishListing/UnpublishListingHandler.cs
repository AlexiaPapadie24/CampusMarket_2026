using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.UnpublishListing;

public sealed class UnpublishListingHandler : ICommandHandler<UnpublishListingCommand, UnpublishListingResponse>
{
    private readonly IListingRepository _listings;
    private readonly IUnitOfWork _unitOfWork;

    public UnpublishListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UnpublishListingResponse>> HandleAsync(UnpublishListingCommand command, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<UnpublishListingResponse>.Failure(listing.Error!);

        // Only the owner can take the listing down.
        if (listing.Value.SellerId != command.SellerId)
            return Result<UnpublishListingResponse>.Failure(Error.Forbidden(
                "Listing.NotOwner",
                "Only the owner of the listing can take it down."));

        // The domain owns the state check: only an Active listing goes back to Draft.
        var unpublished = listing.Value.Unpublish();
        if (!unpublished.IsSuccess)
            return Result<UnpublishListingResponse>.Failure(unpublished.Error!);

        var updated = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!updated.IsSuccess)
            return Result<UnpublishListingResponse>.Failure(updated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<UnpublishListingResponse>.Failure(saved.Error!);

        return Result<UnpublishListingResponse>.Success(UnpublishListingResponse.FromDomain(listing.Value));
    }
}
