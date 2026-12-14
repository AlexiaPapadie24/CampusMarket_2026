using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain.Offers;

/// <summary>
/// Offers are changed in place (like messages): the EF change tracker or the in-memory list
/// keeps the change, and the unit of work saves it.
/// </summary>
public interface IOfferRepository
{
    Task AddAsync(Offer offer, CancellationToken cancellationToken = default);
    Task<Result<Offer>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Offer>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);

    /// <summary>Offers the member made (as buyer) or received (as seller), newest first.</summary>
    Task<IReadOnlyList<Offer>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default);
}
