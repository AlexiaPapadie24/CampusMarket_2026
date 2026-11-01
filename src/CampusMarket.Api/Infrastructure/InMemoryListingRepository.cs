using System.Collections.Concurrent;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// In-memory <see cref="IListingRepository"/> backed by a <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// In-memory implementation used by the default API configuration; registered as a singleton.
/// </summary>
public sealed class InMemoryListingRepository : IListingRepository
{
    private readonly ConcurrentDictionary<Guid, Listing> _listings = new();

    public Task<Result> AddAsync(Listing listing, CancellationToken cancellationToken = default)
        => Task.FromResult(_listings.TryAdd(listing.Id, listing)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Listing.DuplicateId",
                $"A listing with id '{listing.Id}' already exists.")));

    public Task<Result<Listing>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_listings.TryGetValue(id, out var listing)
            ? Result<Listing>.Success(listing)
            : Result<Listing>.Failure(Error.NotFound(
                "Listing.NotFound",
                $"Listing '{id}' was not found.")));

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Listing>>(_listings.Values.ToList());

    public Task<Result> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        if (!_listings.TryGetValue(listing.Id, out var existing))
            return Task.FromResult(Result.Failure(Error.NotFound(
                "Listing.NotFound",
                $"Listing '{listing.Id}' was not found.")));

        return Task.FromResult(_listings.TryUpdate(listing.Id, listing, existing)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Listing.ConcurrencyConflict",
                $"Listing '{listing.Id}' was modified by another operation.")));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_listings.TryRemove(id, out _));
}
