namespace CampusMarket.Api.Features.Offers.MakeOffer;

/// <summary>Body of POST /api/v1/listings/{id}/offers. The buyer comes from the auth cookie.</summary>
public sealed record MakeOfferRequest(decimal Amount);
