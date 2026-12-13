namespace CampusMarket.Api.Features.Offers.RespondToOffer;

/// <summary>CounterAmount is used only with <see cref="OfferAnswer.Counter"/>.</summary>
public sealed record RespondToOfferCommand(Guid OfferId, Guid MemberId, OfferAnswer Answer, decimal? CounterAmount = null);
