using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// Persistence abstraction for the Listing aggregate.
/// Implemented in memory for now; EF Core + SQLite later (Infrastructure teammate).
/// </summary>
public interface IListingRepository
{
    /// <summary>Adds a new listing. A duplicate <see cref="Listing.Id"/> is rejected, never overwritten.</summary>
    Task<Result> AddAsync(Listing listing, CancellationToken cancellationToken = default);

    Task<Result<Listing>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a snapshot of every listing, never the live collection.</summary>
    Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces an existing listing atomically. Fails cleanly when the id does not exist.</summary>
    Task<Result> UpdateAsync(Listing listing, CancellationToken cancellationToken = default);

    /// <summary>Removes the listing. Returns false when the id does not exist.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
