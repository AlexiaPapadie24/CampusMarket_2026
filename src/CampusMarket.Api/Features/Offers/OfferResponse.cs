using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Offers;

/// <summary>One offer as the API returns it. WaitingFor is the member who must answer (null when closed).</summary>
public sealed record OfferResponse(
    Guid Id,
    Guid ListingId,
    Guid BuyerId,
    Guid SellerId,
    decimal Amount,
    decimal? CounterAmount,
    OfferStatus Status,
    decimal? AgreedPrice,
    Guid? WaitingFor,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OfferResponse FromDomain(Offer offer) => new(
        offer.Id,
        offer.ListingId,
        offer.BuyerId,
        offer.SellerId,
        offer.Amount,
        offer.CounterAmount,
        offer.Status,
        offer.AgreedPrice,
        offer.IsOpen ? offer.WaitingFor : null,
        offer.CreatedAt,
        offer.UpdatedAt);
}
