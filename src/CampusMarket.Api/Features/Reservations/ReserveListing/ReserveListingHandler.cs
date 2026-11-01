using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Reservations.ReserveListing;

public sealed class ReserveListingHandler
{
    private const int MaxActiveReservationsPerBuyer = 3;

    private readonly IListingRepository _listings;
    private readonly IMemberRepository _members;
    private readonly IReservationRepository _reservations;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ReserveListingHandler(
        IListingRepository listings,
        IMemberRepository members,
        IReservationRepository reservations,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _listings = listings;
        _members = members;
        _reservations = reservations;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<Reservation>> HandleAsync(ReserveListingCommand command, CancellationToken cancellationToken = default)
    {
        var buyer = await _members.GetByIdAsync(command.BuyerId, cancellationToken);
        if (!buyer.IsSuccess)
            return Result<Reservation>.Failure(buyer.Error!);

        var listing = await _listings.GetByIdAsync(command.ListingId, cancellationToken);
        if (!listing.IsSuccess)
            return Result<Reservation>.Failure(listing.Error!);

        var now = _timeProvider.GetUtcNow();

        // R6 — lazy expiry: release a Reserved listing whose reservation is past ExpiresAt.
        if (listing.Value.Status == ListingStatus.Reserved)
        {
            var active = await _reservations.GetActiveByListingIdAsync(listing.Value.Id, cancellationToken);
            if (active.IsSuccess && !active.Value.IsActive(now))
            {
                // The listing owns the transition; the reservation is passed explicitly because
                // EF Core does not load Listing.Reservations.
                var expired = listing.Value.ExpireReservation(active.Value, now);
                if (!expired.IsSuccess)
                    return Result<Reservation>.Failure(expired.Error!);

                var reservationUpdated = await _reservations.UpdateAsync(active.Value, cancellationToken);
                if (!reservationUpdated.IsSuccess)
                    return Result<Reservation>.Failure(reservationUpdated.Error!);

                var cleanupListingUpdated = await _listings.UpdateAsync(listing.Value, cancellationToken);
                if (!cleanupListingUpdated.IsSuccess)
                    return Result<Reservation>.Failure(cleanupListingUpdated.Error!);

                // Persist the cleanup now: the new reservation may still be rejected by R5.
                var cleanupSaved = await _unitOfWork.SaveChangesAsync(cancellationToken);
                if (!cleanupSaved.IsSuccess)
                    return Result<Reservation>.Failure(cleanupSaved.Error!);
            }
        }

        // R5 — a buyer can hold at most 3 active reservations. Checked before mutating the listing.
        var buyerReservations = await _reservations.GetByBuyerIdAsync(command.BuyerId, cancellationToken);
        var activeCount = buyerReservations.Count(r => r.IsActive(now));
        if (activeCount >= MaxActiveReservationsPerBuyer)
            return Result<Reservation>.Failure(Error.Validation(
                $"A buyer can hold at most {MaxActiveReservationsPerBuyer} active reservations.",
                "Reservation.LimitReached"));

        // R2, R3, R4 — the domain owns the state checks.
        var reserved = listing.Value.Reserve(command.BuyerId, now);
        if (!reserved.IsSuccess)
            return Result<Reservation>.Failure(reserved.Error!);

        var reservation = reserved.Value;

        var added = await _reservations.AddAsync(reservation, cancellationToken);
        if (!added.IsSuccess)
            return Result<Reservation>.Failure(added.Error!);

        var listingUpdated = await _listings.UpdateAsync(listing.Value, cancellationToken);
        if (!listingUpdated.IsSuccess)
            return Result<Reservation>.Failure(listingUpdated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Reservation>.Failure(saved.Error!);

        return Result<Reservation>.Success(reservation);
    }
}
