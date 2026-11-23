using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    public static IEndpointRouteBuilder MapCancelReservationEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.For("/reservations/{id:guid}/cancel"), async (
            Guid id,
            CancelReservationRequest request,
            CancelReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new CancelReservationCommand(id, request.BuyerId), cancellationToken);
            return result.ToHttpResult(reservation => Results.Ok(reservation));
        });

        return app;
    }
}
