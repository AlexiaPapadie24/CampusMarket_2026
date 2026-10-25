using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core <see cref="IReservationRepository"/>. Scoped and staged like <see cref="EfListingRepository"/>.
/// Filters are evaluated on the tracked (live) state, so a reservation expired earlier in the same
/// unit of work is no longer reported as active before the changes are saved.
/// </summary>
public sealed class EfReservationRepository : IReservationRepository
{
    private readonly AppDbContext _db;

    public EfReservationRepository(AppDbContext db) => _db = db;

    public async Task<Result> AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(reservation.Id, cancellationToken))
            return Result.Failure(EfErrors.ReservationDuplicateId(reservation.Id));

        _db.Reservations.Add(reservation);
        return Result.Success();
    }

    public async Task<Result<Reservation>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reservation = await FindLiveAsync(id, cancellationToken);

        return reservation is not null
            ? Result<Reservation>.Success(reservation)
            : Result<Reservation>.Failure(EfErrors.ReservationNotFound(id));
    }

    public async Task<Result<Reservation>> GetActiveByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        // Same rule as InMemory: ListingId matches and Status is Active. ExpiresAt is not considered.
        await _db.Reservations.Where(r => r.ListingId == listingId).LoadAsync(cancellationToken);
        var reservation = _db.Reservations.Local.FirstOrDefault(r =>
            r.ListingId == listingId && r.Status == ReservationStatus.Active);

        return reservation is not null
            ? Result<Reservation>.Success(reservation)
            : Result<Reservation>.Failure(EfErrors.ReservationNoActiveForListing(listingId));
    }

    public async Task<IReadOnlyList<Reservation>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default)
    {
        // Every reservation of the buyer, whatever its status.
        await _db.Reservations.Where(r => r.BuyerId == buyerId).LoadAsync(cancellationToken);
        return _db.Reservations.Local.Where(r => r.BuyerId == buyerId).ToList();
    }

    public async Task<IReadOnlyList<Reservation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _db.Reservations.LoadAsync(cancellationToken);
        return _db.Reservations.Local.ToList();
    }

    public async Task<Result> UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(reservation.Id, cancellationToken);
        if (existing is null)
            return Result.Failure(EfErrors.ReservationNotFound(reservation.Id));

        if (!ReferenceEquals(existing, reservation))
            _db.Entry(existing).CurrentValues.SetValues(reservation);

        return Result.Success();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(id, cancellationToken);
        if (existing is null)
            return false;

        _db.Reservations.Remove(existing);
        return true;
    }

    private EntityEntry<Reservation>? FindTracked(Guid id)
        => _db.ChangeTracker.Entries<Reservation>().FirstOrDefault(e => e.Entity.Id == id);

    // A row staged for deletion still exists in the database until the unit of work commits.
    private async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
        => FindTracked(id) is not null
           || await _db.Reservations.AnyAsync(r => r.Id == id, cancellationToken);

    private async Task<Reservation?> FindLiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var tracked = FindTracked(id);
        if (tracked is not null)
            return tracked.State == EntityState.Deleted ? null : tracked.Entity;

        return await _db.Reservations.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }
}
