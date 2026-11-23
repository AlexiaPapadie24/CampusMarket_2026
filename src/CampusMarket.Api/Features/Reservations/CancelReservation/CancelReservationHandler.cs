using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Reservations.CancelReservation;

public sealed class CancelReservationHandler
{
    private readonly IListingRepository _listings;
    private readonly IReservationRepository _reservations;
    private readonly IUnitOfWork _unitOfWork;

    public CancelReservationHandler(
        IListingRepository listings,
        IReservationRepository reservations,
        IUnitOfWork unitOfWork)
    {
        _listings = listings;
        _reservations = reservations;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Reservation>> HandleAsync(CancelReservationCommand command, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(command.ReservationId, cancellationToken);
        if (!reservation.IsSuccess)
            return Result<Reservation>.Failure(reservation.Error!);

        if (reservation.Value.BuyerId != command.BuyerId)
            return Result<Reservation>.Failure(Error.Validation(
                "Only the buyer who made the reservation can cancel it.",
                "Reservation.NotOwner"));

        var listing = await _listings.GetByIdAsync(reservation.Value.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<Reservation>.Failure(listing.Error!);
        var cancelled = listing.Value.CancelReservation(reservation.Value);
        if (!cancelled.IsSuccess)
            return Result<Reservation>.Failure(cancelled.Error!);

        var reservationUpdated = await _reservations.UpdateAsync(reservation.Value, cancellationToken);
        if (!reservationUpdated.IsSuccess)
            return Result<Reservation>.Failure(reservationUpdated.Error!);

        var listingUpdated = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!listingUpdated.IsSuccess)
            return Result<Reservation>.Failure(listingUpdated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Reservation>.Failure(saved.Error!);

        return Result<Reservation>.Success(reservation.Value);
    }
}
