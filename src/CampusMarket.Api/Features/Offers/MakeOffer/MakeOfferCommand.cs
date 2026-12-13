namespace CampusMarket.Api.Features.Offers.MakeOffer;

public sealed record MakeOfferCommand(Guid ListingId, Guid BuyerId, decimal Amount);
