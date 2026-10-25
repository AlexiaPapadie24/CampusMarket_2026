using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.UnitTests.Fakes;

/// <summary>
/// Decorates the real repository and fails only the call a test selects. The happy path
/// keeps using the real in-memory implementation.
/// </summary>
internal sealed class FailingListingRepository(IListingRepository inner) : IListingRepository
{
    public Error? AddError { get; set; }

    public Error? UpdateError { get; set; }

    /// <summary>Simulates a row deleted between <c>GetByIdAsync</c> and <c>DeleteAsync</c>.</summary>
    public bool DeleteReturnsFalse { get; set; }

    public Task<Result> AddAsync(Listing listing, CancellationToken cancellationToken = default)
        => AddError is null
            ? inner.AddAsync(listing, cancellationToken)
            : Task.FromResult(Result.Failure(AddError));

    public Task<Result<Listing>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => inner.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default)
        => inner.GetAllAsync(cancellationToken);

    public Task<Result> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
        => UpdateError is null
            ? inner.UpdateAsync(listing, cancellationToken)
            : Task.FromResult(Result.Failure(UpdateError));

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => DeleteReturnsFalse
            ? Task.FromResult(false)
            : inner.DeleteAsync(id, cancellationToken);
}
