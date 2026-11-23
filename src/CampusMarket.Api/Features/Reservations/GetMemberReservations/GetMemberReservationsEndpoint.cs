using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Reservations.GetMemberReservations;

public static class GetMemberReservationsEndpoint
{
    public static IEndpointRouteBuilder MapGetMemberReservationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.For("/members/{id:guid}/reservations"), async (
            Guid id,
            GetMemberReservationsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, cancellationToken);
            return result.ToHttpResult(list => Results.Ok(list));
        });

        return app;
    }
}
