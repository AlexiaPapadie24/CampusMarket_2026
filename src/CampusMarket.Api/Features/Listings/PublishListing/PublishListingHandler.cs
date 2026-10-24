using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.PublishListing;

public sealed class PublishListingHandler : ICommandHandler<PublishListingCommand, PublishListingResponse>
{
    private readonly IListingRepository _listings;
    private readonly IUnitOfWork _unitOfWork;

    public PublishListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PublishListingResponse>> HandleAsync(PublishListingCommand command, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<PublishListingResponse>.Failure(listing.Error!);

        // UC4 — only the owner can publish.
        if (listing.Value.SellerId != command.SellerId)
            return Result<PublishListingResponse>.Failure(Error.Forbidden(
                "Listing.NotOwner",
                "Only the owner of the listing can publish it."));

        // R1 — the domain owns the state check.
        var published = listing.Value.Publish();
        if (!published.IsSuccess)
            return Result<PublishListingResponse>.Failure(published.Error!);

        var updated = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!updated.IsSuccess)
            return Result<PublishListingResponse>.Failure(updated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<PublishListingResponse>.Failure(saved.Error!);

        return Result<PublishListingResponse>.Success(PublishListingResponse.FromDomain(listing.Value));
    }
}
