using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Reservations.ReserveListing;

public static class ReserveListingEndpoint
{
    public static IEndpointRouteBuilder MapReserveListingEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.For("/listings/{id:guid}/reservations"), async (
            Guid id,
            HttpContext context,
            ReserveListingHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!context.User.TryGetMemberId(out var buyerId))
                return TypedResults.Unauthorized();

            var command = new ReserveListingCommand(id, buyerId);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult(reservation =>
                Results.Created(ApiRoutes.For($"/reservations/{reservation.Id}"), reservation));
        })
        .RequireAuthorization()
        .AddEndpointFilter<AntiforgeryEndpointFilter>();

        return app;
    }
}
