using System.Collections.Concurrent;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Reservations;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// In-memory <see cref="IReservationRepository"/> backed by a <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// Registered as a singleton.
/// </summary>
public sealed class InMemoryReservationRepository : IReservationRepository
{
    private readonly ConcurrentDictionary<Guid, Reservation> _reservations = new();

    public Task<Result> AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
        => Task.FromResult(_reservations.TryAdd(reservation.Id, reservation)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Reservation.DuplicateId",
                $"A reservation with id '{reservation.Id}' already exists.")));

    public Task<Result<Reservation>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_reservations.TryGetValue(id, out var reservation)
            ? Result<Reservation>.Success(reservation)
            : Result<Reservation>.Failure(Error.NotFound(
                "Reservation.NotFound",
                $"Reservation '{id}' was not found.")));

    public Task<Result<Reservation>> GetActiveByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var reservation = _reservations.Values.FirstOrDefault(r =>
            r.ListingId == listingId && r.Status == ReservationStatus.Active);

        return Task.FromResult(reservation is not null
            ? Result<Reservation>.Success(reservation)
            : Result<Reservation>.Failure(Error.NotFound(
                "Reservation.NotFound",
                $"No active reservation was found for listing '{listingId}'.")));
    }

    public Task<IReadOnlyList<Reservation>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Reservation>>(
            _reservations.Values.Where(r => r.BuyerId == buyerId).ToList());

    public Task<IReadOnlyList<Reservation>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Reservation>>(_reservations.Values.ToList());

    public Task<Result> UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        if (!_reservations.TryGetValue(reservation.Id, out var existing))
            return Task.FromResult(Result.Failure(Error.NotFound(
                "Reservation.NotFound",
                $"Reservation '{reservation.Id}' was not found.")));

        return Task.FromResult(_reservations.TryUpdate(reservation.Id, reservation, existing)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Reservation.ConcurrencyConflict",
                $"Reservation '{reservation.Id}' was modified by another operation.")));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_reservations.TryRemove(id, out _));
}
