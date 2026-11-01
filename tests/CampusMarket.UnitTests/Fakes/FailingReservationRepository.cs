using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Reservations;

namespace CampusMarket.UnitTests.Fakes;

/// <summary>
/// Decorates the real repository and fails only the call a test selects. The happy path
/// keeps using the real in-memory implementation.
/// </summary>
internal sealed class FailingReservationRepository(IReservationRepository inner) : IReservationRepository
{
    public Error? AddError { get; set; }

    public Error? UpdateError { get; set; }

    /// <summary>Returns a reservation that does not belong to the requested listing.</summary>
    public Reservation? ActiveByListingOverride { get; set; }

    public Task<Result> AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
        => AddError is null
            ? inner.AddAsync(reservation, cancellationToken)
            : Task.FromResult(Result.Failure(AddError));

    public Task<Result<Reservation>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => inner.GetByIdAsync(id, cancellationToken);

    public Task<Result<Reservation>> GetActiveByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
        => ActiveByListingOverride is null
            ? inner.GetActiveByListingIdAsync(listingId, cancellationToken)
            : Task.FromResult(Result<Reservation>.Success(ActiveByListingOverride));

    public Task<IReadOnlyList<Reservation>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default)
        => inner.GetByBuyerIdAsync(buyerId, cancellationToken);

    public Task<IReadOnlyList<Reservation>> GetAllAsync(CancellationToken cancellationToken = default)
        => inner.GetAllAsync(cancellationToken);

    public Task<Result> UpdateAsync(Reservation reservation, CancellationToken cancellationToken = default)
        => UpdateError is null
            ? inner.UpdateAsync(reservation, cancellationToken)
            : Task.FromResult(Result.Failure(UpdateError));

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => inner.DeleteAsync(id, cancellationToken);
}
