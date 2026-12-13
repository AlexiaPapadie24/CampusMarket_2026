using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Reservations.GetMemberReservations;

public static class GetMemberReservationsEndpoint
{
    // GET /api/v1/me/reservations
    public static RouteGroupBuilder MapGetMemberReservationsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("me/reservations", HandleAsync);
        return group;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        GetMemberReservationsHandler handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(memberId, cancellationToken);
        return result.ToHttpResult(list => Results.Ok(list));
    }
}
