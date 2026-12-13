using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.ConfirmSale;

public static class ConfirmSaleEndpoint
{
    // POST /api/v1/listings/{id}/confirm-sale
    public static RouteGroupBuilder MapConfirmSaleEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("{id:guid}/confirm-sale", HandleAsync)
            .RequireAuthorization()                        // only a signed-in member
            .AddEndpointFilter<AntiforgeryEndpointFilter>(); // and only with a valid CSRF token
        return group;
    }

    private static async Task<Results<UnauthorizedHttpResult, Ok<ConfirmSaleResponse>, BadRequest<ErrorPayload>, JsonHttpResult<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            Guid id,
            ConfirmSaleRequest request,
            HttpContext context,
            ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse> handler,
            CancellationToken cancellationToken)
    {
        // The seller is the signed-in member (from the auth cookie), never a value sent by the client.
        if (!context.User.TryGetMemberId(out var sellerId))
            return TypedResults.Unauthorized();

        var command = new ConfirmSaleCommand(id, sellerId, request.SoldPrice);
        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Forbidden => TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden),   // not the owner
            ErrorType.NotFound => TypedResults.NotFound(payload),
            ErrorType.Conflict => TypedResults.Conflict(payload),                                            // not reserved, expired or concurrent change
            _ => TypedResults.BadRequest(payload)                                                            // invalid sold price
        };
    }
}
