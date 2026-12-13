using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain.Offers;

/// <summary>Errors shared by both offer repositories.</summary>
public static class OfferErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("Offer.NotFound", $"Offer '{id}' was not found.");
}
