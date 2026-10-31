using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Reservations.ReserveListing;

public static class ReserveListingEndpoint
{
    public static IEndpointRouteBuilder MapReserveListingEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.For("/listings/{id:guid}/reservations"), async (
            Guid id,
            ReserveListingRequest request,
            ReserveListingHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new ReserveListingCommand(id, request.BuyerId);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult(reservation =>
                Results.Created(ApiRoutes.For($"/reservations/{reservation.Id}"), reservation));
        });

        return app;
    }
}
