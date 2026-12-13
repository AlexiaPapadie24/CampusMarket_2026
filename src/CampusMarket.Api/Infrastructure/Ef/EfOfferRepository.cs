using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Offers;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

public sealed class EfOfferRepository : IOfferRepository
{
    private readonly AppDbContext _db;

    public EfOfferRepository(AppDbContext db) => _db = db;

    public Task AddAsync(Offer offer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _db.Offers.Add(offer);
        return Task.CompletedTask;
    }

    public async Task<Result<Offer>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var offer = await _db.Offers.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        return offer is not null
            ? Result<Offer>.Success(offer)
            : Result<Offer>.Failure(OfferErrors.NotFound(id));
    }

    public async Task<IReadOnlyList<Offer>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
        => await _db.Offers.Where(o => o.ListingId == listingId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Offer>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        var offers = await _db.Offers
            .Where(o => o.BuyerId == memberId || o.SellerId == memberId)
            .ToListAsync(cancellationToken);

        // Sorted in memory: SQLite cannot order by DateTimeOffset.
        return offers.OrderByDescending(o => o.UpdatedAt).ToList();
    }
}
