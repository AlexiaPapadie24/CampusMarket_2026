using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// Persistence abstraction for the Reservation aggregate.
/// Implemented in memory for now; EF Core + SQLite later (Infrastructure teammate).
/// </summary>
public interface IReservationRepository
{
    Task<Result> AddAsync(Reservation reservation, CancellationToken cancellationToken = default);

    Task<Result<Reservation>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns the reservation currently holding the listing, if any.</summary>
    Task<Result<Reservation>> GetActiveByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reservation>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default);

    /// <summary>Returns a snapshot of every reservation, never the live collection.</summary>
    Task<IReadOnlyList<Reservation>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces an existing reservation atomically. Fails cleanly when the id does not exist.</summary>
    Task<Result> UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default);

    /// <summary>Removes the reservation. Returns false when the id does not exist.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
