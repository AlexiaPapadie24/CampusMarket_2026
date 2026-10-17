using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain;

/// <summary>
/// Reservation aggregate. A reservation holds a listing for 48 hours (R6).
/// </summary>
public class Reservation
{
    public const int LifetimeHours = 48;

    public Guid Id { get; private set; }
    public Guid ListingId { get; private set; }
    public Guid BuyerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public ReservationStatus Status { get; private set; }

    private Reservation() { } // EF Core

    // Only the Listing aggregate creates reservations.
    internal static Reservation Create(Guid listingId, Guid buyerId, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ListingId = listingId,
        BuyerId = buyerId,
        CreatedAt = now,
        ExpiresAt = now.AddHours(LifetimeHours),
        Status = ReservationStatus.Active
    };

    /// <summary>R6 — a reservation is active only while it is not past its expiry.</summary>
    public bool IsActive(DateTimeOffset now)
        => Status == ReservationStatus.Active && now < ExpiresAt;

    public Result Cancel() => TransitionTo(ReservationStatus.Cancelled);

    public Result Complete() => TransitionTo(ReservationStatus.Completed);

    public Result Expire() => TransitionTo(ReservationStatus.Expired);

    private Result TransitionTo(ReservationStatus target)
    {
        if (Status != ReservationStatus.Active)
            return Result.Failure(Error.Conflict("Reservation.NotActive", "Only an active reservation can change state."));

        Status = target;
        return Result.Success();
    }
}
