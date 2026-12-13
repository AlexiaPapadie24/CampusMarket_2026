using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.DeleteListing;

public sealed class DeleteListingHandler : ICommandHandler<DeleteListingCommand>
{
    private readonly IListingRepository _listings;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(DeleteListingCommand command, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result.Failure(listing.Error!);

        if (listing.Value.SellerId != command.SellerId)
            return Result.Failure(Error.Forbidden(
                "Listing.NotOwner",
                "Only the owner of the listing can delete it."));

        // The domain rejects Reserved/Sold with Listing.NotEditable (409).
        var editable = listing.Value.EnsureEditable();
        if (!editable.IsSuccess)
            return editable;

        var deleted = await _listings.DeleteAsync(command.ListingId, cancellationToken);
        if (!deleted)
            return Result.Failure(Error.NotFound(
                "Listing.NotFound",
                $"Listing '{command.ListingId}' was not found."));

        return await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
