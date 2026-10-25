using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core <see cref="IListingRepository"/>. Scoped: it shares the request's <see cref="AppDbContext"/>
/// with the other repositories. Add/Update/Delete only stage changes; <see cref="EfUnitOfWork"/> commits.
/// Like the InMemory repository it answers from the live state of the unit of work: lookups return
/// the tracked instance, and a row staged for deletion is already gone.
/// </summary>
public sealed class EfListingRepository : IListingRepository
{
    private readonly AppDbContext _db;

    public EfListingRepository(AppDbContext db) => _db = db;

    public async Task<Result> AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(listing.Id, cancellationToken))
            return Result.Failure(EfErrors.ListingDuplicateId(listing.Id));

        _db.Listings.Add(listing);
        return Result.Success();
    }

    public async Task<Result<Listing>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var listing = await FindLiveAsync(id, cancellationToken);

        return listing is not null
            ? Result<Listing>.Success(listing)
            : Result<Listing>.Failure(EfErrors.ListingNotFound(id));
    }

    public async Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // Load every persisted row into the tracker, then snapshot the tracked state
        // (persisted rows + staged adds - staged deletes), never a live collection.
        await _db.Listings.LoadAsync(cancellationToken);
        return _db.Listings.Local.ToList();
    }

    public async Task<Result> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(listing.Id, cancellationToken);
        if (existing is null)
            return Result.Failure(EfErrors.ListingNotFound(listing.Id));

        // Normal flow: the handler loaded the listing through this repository, so it is the tracked
        // instance and its changes are already detected. A different instance replaces the values of
        // the tracked row (InMemory replaces the stored instance). The original Version loaded from
        // the database stays the concurrency token, so a stale write is detected on save.
        if (!ReferenceEquals(existing, listing))
            _db.Entry(existing).CurrentValues.SetValues(listing);

        return Result.Success();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(id, cancellationToken);
        if (existing is null)
            return false;

        _db.Listings.Remove(existing);
        return true;
    }

    private EntityEntry<Listing>? FindTracked(Guid id)
        => _db.ChangeTracker.Entries<Listing>().FirstOrDefault(e => e.Entity.Id == id);

    // A row staged for deletion still exists in the database until the unit of work commits.
    private async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
        => FindTracked(id) is not null
           || await _db.Listings.AnyAsync(l => l.Id == id, cancellationToken);

    private async Task<Listing?> FindLiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var tracked = FindTracked(id);
        if (tracked is not null)
            return tracked.State == EntityState.Deleted ? null : tracked.Entity;

        return await _db.Listings.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }
}
