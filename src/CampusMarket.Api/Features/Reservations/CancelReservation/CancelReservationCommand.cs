namespace CampusMarket.Api.Features.Reservations.CancelReservation;

public sealed record CancelReservationCommand(Guid ReservationId, Guid BuyerId);
