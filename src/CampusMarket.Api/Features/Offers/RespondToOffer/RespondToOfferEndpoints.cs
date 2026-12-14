using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Offers.RespondToOffer;

public static class RespondToOfferEndpoints
{
    // POST /api/v1/offers/{id}/accept | /reject | /counter
    public static RouteGroupBuilder MapRespondToOfferEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("offers/{id:guid}/accept", AcceptAsync).AddEndpointFilter<AntiforgeryEndpointFilter>();
        group.MapPost("offers/{id:guid}/reject", RejectAsync).AddEndpointFilter<AntiforgeryEndpointFilter>();
        group.MapPost("offers/{id:guid}/counter", CounterAsync).AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    internal static Task<IResult> AcceptAsync(
        Guid id, HttpContext context, ICommandHandler<RespondToOfferCommand, OfferResponse> handler, CancellationToken cancellationToken)
        => AnswerAsync(id, OfferAnswer.Accept, null, context, handler, cancellationToken);

    internal static Task<IResult> RejectAsync(
        Guid id, HttpContext context, ICommandHandler<RespondToOfferCommand, OfferResponse> handler, CancellationToken cancellationToken)
        => AnswerAsync(id, OfferAnswer.Reject, null, context, handler, cancellationToken);

    internal static Task<IResult> CounterAsync(
        Guid id, CounterOfferRequest request, HttpContext context,
        ICommandHandler<RespondToOfferCommand, OfferResponse> handler, CancellationToken cancellationToken)
        => AnswerAsync(id, OfferAnswer.Counter, request.Amount, context, handler, cancellationToken);

    // The member who answers comes from the auth cookie.
    private static async Task<IResult> AnswerAsync(
        Guid id, OfferAnswer answer, decimal? counterAmount, HttpContext context,
        ICommandHandler<RespondToOfferCommand, OfferResponse> handler, CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new RespondToOfferCommand(id, memberId, answer, counterAmount), cancellationToken);
        return result.ToHttpResult();
    }
}
