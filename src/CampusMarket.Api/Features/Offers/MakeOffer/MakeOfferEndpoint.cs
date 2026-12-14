using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Offers.MakeOffer;

public static class MakeOfferEndpoint
{
    // POST /api/v1/listings/{id}/offers
    public static RouteGroupBuilder MapMakeOfferEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("listings/{id:guid}/offers", HandleAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    internal static async Task<IResult> HandleAsync(
        Guid id,
        MakeOfferRequest request,
        HttpContext context,
        ICommandHandler<MakeOfferCommand, OfferResponse> handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var buyerId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new MakeOfferCommand(id, buyerId, request.Amount), cancellationToken);
        return result.ToHttpResult(offer => Results.Created(ApiRoutes.For($"/offers/{offer.Id}"), offer));
    }
}
