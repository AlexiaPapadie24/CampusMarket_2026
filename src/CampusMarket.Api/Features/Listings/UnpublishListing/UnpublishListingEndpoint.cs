using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.UnpublishListing;

public static class UnpublishListingEndpoint
{
    // POST /api/v1/listings/{id}/unpublish — takes the flyer down from the board (Active -> Draft)
    public static RouteGroupBuilder MapUnpublishListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("{id:guid}/unpublish", HandleAsync);
        return group;
    }

    private static async Task<Results<Ok<UnpublishListingResponse>, BadRequest<ErrorPayload>, JsonHttpResult<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            Guid id,
            UnpublishListingRequest request,
            ICommandHandler<UnpublishListingCommand, UnpublishListingResponse> handler,
            CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new UnpublishListingCommand(id, request.SellerId), cancellationToken);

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
