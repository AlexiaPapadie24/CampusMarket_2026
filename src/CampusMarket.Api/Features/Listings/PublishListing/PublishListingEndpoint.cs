using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.PublishListing;

public static class PublishListingEndpoint
{
    // POST /api/v1/listings/{id}/publish
    public static RouteGroupBuilder MapPublishListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("{id:guid}/publish", HandleAsync);
        return group;
    }

    private static async Task<Results<Ok<PublishListingResponse>, BadRequest<ErrorPayload>, JsonHttpResult<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            Guid id,
            PublishListingRequest request,
            ICommandHandler<PublishListingCommand, PublishListingResponse> handler,
            CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new PublishListingCommand(id, request.SellerId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Forbidden => TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden),   // not the owner
            ErrorType.NotFound => TypedResults.NotFound(payload),
            ErrorType.Conflict => TypedResults.Conflict(payload),
            _ => TypedResults.BadRequest(payload)                                                            // not a draft (R1)
        };
    }
}
