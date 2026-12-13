using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Offers;

namespace CampusMarket.Api.Infrastructure;

/// <summary>In-memory <see cref="IOfferRepository"/>. Registered as a singleton.</summary>
public sealed class InMemoryOfferRepository : IOfferRepository
{
    private readonly List<Offer> _offers = [];
    private readonly Lock _gate = new();

    public Task AddAsync(Offer offer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _offers.Add(offer);
        }
        return Task.CompletedTask;
    }

    public Task<Result<Offer>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == id);
            return Task.FromResult(offer is not null
                ? Result<Offer>.Success(offer)
                : Result<Offer>.Failure(OfferErrors.NotFound(id)));
        }
    }

    public Task<IReadOnlyList<Offer>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Offer> result = _offers.Where(o => o.ListingId == listingId).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Offer>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Offer> result = _offers
                .Where(o => o.BuyerId == memberId || o.SellerId == memberId)
                .OrderByDescending(o => o.UpdatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }
}
