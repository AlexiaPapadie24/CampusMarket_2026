namespace CampusMarket.Api.Features.Offers.RespondToOffer;

/// <summary>Body of POST /api/v1/offers/{id}/counter.</summary>
public sealed record CounterOfferRequest(decimal Amount);
