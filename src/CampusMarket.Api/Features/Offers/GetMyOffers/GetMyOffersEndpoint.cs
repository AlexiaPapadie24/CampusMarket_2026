using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;

namespace CampusMarket.Api.Features.Offers.GetMyOffers;

public static class GetMyOffersEndpoint
{
    // GET /api/v1/me/offers
    public static RouteGroupBuilder MapGetMyOffersEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("me/offers", HandleAsync);
        return group;
    }

    internal static async Task<IResult> HandleAsync(
        HttpContext context,
        IQueryHandler<GetMyOffersQuery, IReadOnlyList<OfferResponse>> handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new GetMyOffersQuery(memberId), cancellationToken);
        return result.ToHttpResult();
    }
}
