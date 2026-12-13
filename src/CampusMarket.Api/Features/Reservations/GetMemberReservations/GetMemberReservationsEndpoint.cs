using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Reservations.GetMemberReservations;

public static class GetMemberReservationsEndpoint
{
    public static IEndpointRouteBuilder MapGetMemberReservationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.For("/me/reservations"), async (
            HttpContext context,
            GetMemberReservationsHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!context.User.TryGetMemberId(out var memberId))
                return TypedResults.Unauthorized();

            var result = await handler.HandleAsync(memberId, cancellationToken);
            return result.ToHttpResult(list => Results.Ok(list));
        })
        .RequireAuthorization();

        return app;
    }
}
