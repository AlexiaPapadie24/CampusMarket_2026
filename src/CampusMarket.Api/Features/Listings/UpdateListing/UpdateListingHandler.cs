using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public sealed class UpdateListingHandler : ICommandHandler<UpdateListingCommand, UpdateListingResponse>
{
    private readonly IListingRepository _listings;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UpdateListingResponse>> HandleAsync(UpdateListingCommand command, CancellationToken cancellationToken = default)
    {
        var errors = UpdateListingValidator.Validate(command);
        if (errors.Count > 0)
            return Result<UpdateListingResponse>.Failure(Error.Validation(string.Join(" ", errors)));

        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<UpdateListingResponse>.Failure(listing.Error!);

        if (listing.Value.SellerId != command.SellerId)
            return Result<UpdateListingResponse>.Failure(Error.Forbidden(
                "Listing.NotOwner",
                "Only the owner of the listing can edit it."));

        var askingPrice = Money.Create(command.AskingPrice);
        if (!askingPrice.IsSuccess)
            return Result<UpdateListingResponse>.Failure(askingPrice.Error!);

        var originalPrice = Money.Create(command.OriginalPrice);
        if (!originalPrice.IsSuccess)
            return Result<UpdateListingResponse>.Failure(originalPrice.Error!);

        // The domain rejects Reserved/Sold with Listing.NotEditable (409) and increments Version.
        var updated = listing.Value.Update(
            command.Title,
            command.Category,
            command.Condition,
            askingPrice.Value,
            originalPrice.Value,
            command.AgeInMonths);
        if (!updated.IsSuccess)
            return Result<UpdateListingResponse>.Failure(updated.Error!);

        var persisted = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!persisted.IsSuccess)
            return Result<UpdateListingResponse>.Failure(persisted.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<UpdateListingResponse>.Failure(saved.Error!);

        return Result<UpdateListingResponse>.Success(UpdateListingResponse.FromDomain(listing.Value));
    }
}
