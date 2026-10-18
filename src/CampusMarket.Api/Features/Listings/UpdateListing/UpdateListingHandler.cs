using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public sealed class UpdateListingHandler
{
    private readonly IListingRepository _listings;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateListingHandler(IListingRepository listings, IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Listing>> HandleAsync(UpdateListingCommand command, CancellationToken cancellationToken = default)
    {
        var errors = UpdateListingValidator.Validate(command);
        if (errors.Count > 0)
            return Result<Listing>.Failure(Error.Validation(string.Join(" ", errors)));

        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return listing;

        // The domain rejects Reserved/Sold with Listing.NotEditable (409) and increments Version.
        var askingPrice = Money.Create(command.AskingPrice);
        if (!askingPrice.IsSuccess)
            return Result<Listing>.Failure(askingPrice.Error!);

        var originalPrice = Money.Create(command.OriginalPrice);
        if (!originalPrice.IsSuccess)
            return Result<Listing>.Failure(originalPrice.Error!);

        var updated = listing.Value.Update(
            command.Title,
            command.Category,
            command.Condition,
            askingPrice.Value,
            originalPrice.Value,
            command.AgeInMonths);

        if (!updated.IsSuccess)
            return Result<Listing>.Failure(updated.Error!);

        var persisted = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!persisted.IsSuccess)
            return Result<Listing>.Failure(persisted.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Listing>.Failure(saved.Error!);

        return Result<Listing>.Success(listing.Value);
    }
}
