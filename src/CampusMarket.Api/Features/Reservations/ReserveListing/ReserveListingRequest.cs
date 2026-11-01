namespace CampusMarket.Api.Features.Reservations.ReserveListing;

/// <summary>Body of POST /api/v1/listings/{id}/reservations. No authentication in scope, so the buyer id travels in the body.</summary>
public sealed record ReserveListingRequest(Guid BuyerId);
