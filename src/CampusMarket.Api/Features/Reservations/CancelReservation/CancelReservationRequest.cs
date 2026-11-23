namespace CampusMarket.Api.Features.Reservations.CancelReservation;

/// <summary>Body of POST /api/v1/reservations/{id}/cancel. No authentication in scope, so the buyer id travels in the body.</summary>
public sealed record CancelReservationRequest(Guid BuyerId);
