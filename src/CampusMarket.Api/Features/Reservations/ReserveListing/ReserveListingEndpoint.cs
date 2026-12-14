using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Reservations.ReserveListing;

public static class ReserveListingEndpoint
{
    // POST /api/v1/listings/{id}/reservations
    public static RouteGroupBuilder MapReserveListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("listings/{id:guid}/reservations", HandleAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        HttpContext context,
        ReserveListingHandler handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var buyerId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new ReserveListingCommand(id, buyerId), cancellationToken);

        return result.ToHttpResult(reservation =>
            Results.Created(ApiRoutes.For($"/reservations/{reservation.Id}"), reservation));
    }
}
