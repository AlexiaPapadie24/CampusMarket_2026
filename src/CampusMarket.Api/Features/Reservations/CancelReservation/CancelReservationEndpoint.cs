using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    public static IEndpointRouteBuilder MapCancelReservationEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.For("/reservations/{id:guid}/cancel"), async (
            Guid id,
            HttpContext context,
            CancelReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!context.User.TryGetMemberId(out var buyerId))
                return TypedResults.Unauthorized();

            var result = await handler.HandleAsync(new CancelReservationCommand(id, buyerId), cancellationToken);
            return result.ToHttpResult(reservation => Results.Ok(reservation));
        })
        .RequireAuthorization()
        .AddEndpointFilter<AntiforgeryEndpointFilter>();

        return app;
    }
}
