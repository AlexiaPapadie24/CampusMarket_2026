using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.UnpublishListing;

public static class UnpublishListingEndpoint
{
    // POST /api/v1/listings/{id}/unpublish — takes the flyer down from the board (Active -> Draft)
    public static RouteGroupBuilder MapUnpublishListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("{id:guid}/unpublish", HandleAsync)
            .RequireAuthorization()                        // only a signed-in member
            .AddEndpointFilter<AntiforgeryEndpointFilter>(); // and only with a valid CSRF token
        return group;
    }

    private static async Task<Results<UnauthorizedHttpResult, Ok<UnpublishListingResponse>, BadRequest<ErrorPayload>, JsonHttpResult<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            Guid id,
            HttpContext context,
            ICommandHandler<UnpublishListingCommand, UnpublishListingResponse> handler,
            CancellationToken cancellationToken)
    {
        // The seller is the signed-in member (from the auth cookie), never a value sent by the client.
        if (!context.User.TryGetMemberId(out var sellerId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new UnpublishListingCommand(id, sellerId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Forbidden => TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden),   // not the owner
            ErrorType.NotFound => TypedResults.NotFound(payload),
            ErrorType.Conflict => TypedResults.Conflict(payload),
            _ => TypedResults.BadRequest(payload)                                                            // not active
        };
    }
}
