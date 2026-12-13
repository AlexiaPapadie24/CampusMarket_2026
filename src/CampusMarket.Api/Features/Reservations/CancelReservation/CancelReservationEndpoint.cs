using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Reservations.CancelReservation;

public static class CancelReservationEndpoint
{
    // POST /api/v1/reservations/{id}/cancel
    public static RouteGroupBuilder MapCancelReservationEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("reservations/{id:guid}/cancel", HandleAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        HttpContext context,
        CancelReservationHandler handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var buyerId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new CancelReservationCommand(id, buyerId), cancellationToken);
        return result.ToHttpResult(reservation => Results.Ok(reservation));
    }
}
