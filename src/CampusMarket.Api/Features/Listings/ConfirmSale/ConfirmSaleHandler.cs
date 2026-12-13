using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Listings.ConfirmSale;

public sealed class ConfirmSaleHandler : ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse>
{
    private readonly IListingRepository _listings;
    private readonly IReservationRepository _reservations;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ConfirmSaleHandler(
        IListingRepository listings,
        IReservationRepository reservations,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _listings = listings;
        _reservations = reservations;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ConfirmSaleResponse>> HandleAsync(ConfirmSaleCommand command, CancellationToken cancellationToken = default)
    {
        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(listing.Error!);

        // R7 — only the seller can confirm the sale.
        if (listing.Value.SellerId != command.SellerId)
            return Result<ConfirmSaleResponse>.Failure(Error.Forbidden(
                "Listing.NotOwner",
                "Only the owner of the listing can confirm the sale."));

        var soldPrice = Money.Create(command.SoldPrice);
        if (!soldPrice.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(soldPrice.Error!);

        // R7 — only a reserved listing can be sold.
        var reservation = await _reservations.GetActiveByListingIdAsync(listing.Value.Id, cancellationToken);
        if (!reservation.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(Error.Conflict(
                "Listing.NotReserved",
                "Only a reserved listing can be sold."));

        // R6 — a reservation older than 48h has expired: release the listing and refuse the sale.
        var now = _timeProvider.GetUtcNow();
        if (!reservation.Value.IsActive(now))
            return await ReleaseExpiredAsync(listing.Value, reservation.Value, now, cancellationToken);

        // The domain completes the reservation and marks the listing as Sold.
        var sold = listing.Value.MarkSold(reservation.Value, soldPrice.Value);
        if (!sold.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(sold.Error!);

        var saved = await SaveAsync(listing.Value, reservation.Value, cancellationToken);
        if (!saved.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(saved.Error!);

        return Result<ConfirmSaleResponse>.Success(ConfirmSaleResponse.FromDomain(listing.Value));
    }

    // The reservation expired: the domain releases the listing, we save that, then refuse the sale.
    private async Task<Result<ConfirmSaleResponse>> ReleaseExpiredAsync(
        Listing listing, Reservation reservation, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var expired = listing.ExpireReservation(reservation, now);
        if (!expired.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(expired.Error!);

        var saved = await SaveAsync(listing, reservation, cancellationToken);
        if (!saved.IsSuccess)
            return Result<ConfirmSaleResponse>.Failure(saved.Error!);

        return Result<ConfirmSaleResponse>.Failure(Error.Conflict(
            "Reservation.Expired",
            "The reservation has expired, so the sale cannot be confirmed."));
    }

    // Saves the reservation and the listing together (one unit of work).
    private async Task<Result> SaveAsync(Listing listing, Reservation reservation, CancellationToken cancellationToken)
    {
        var reservationUpdated = await _reservations.UpdateAsync(reservation, cancellationToken);
        if (!reservationUpdated.IsSuccess)
            return reservationUpdated;

        var listingUpdated = await _listings.UpdateAsync(listing, cancellationToken);
        if (!listingUpdated.IsSuccess)
            return listingUpdated;

        return await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
