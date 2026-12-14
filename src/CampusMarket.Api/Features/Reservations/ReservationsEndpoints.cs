using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Reservations.CancelReservation;
using CampusMarket.Api.Features.Reservations.GetMemberReservations;
using CampusMarket.Api.Features.Reservations.ReserveListing;

namespace CampusMarket.Api.Features.Reservations;

/// <summary>
/// Endpoint group for reservations, in the same style as the Listings group: one group,
/// each slice declares only its relative route. Every route needs a signed-in member
/// (the buyer is read from the auth cookie, never from the request body).
/// </summary>
public static class ReservationsEndpoints
{
    public static IEndpointRouteBuilder MapReservationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Prefix).RequireAuthorization();

        group.MapReserveListingEndpoint();         // POST /api/v1/listings/{id}/reservations
        group.MapCancelReservationEndpoint();      // POST /api/v1/reservations/{id}/cancel
        group.MapGetMemberReservationsEndpoint();  // GET  /api/v1/me/reservations

        return app;
    }
}
