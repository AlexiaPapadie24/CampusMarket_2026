using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    // PUT /api/v1/listings/{id}
    public static RouteGroupBuilder MapUpdateListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPut("{id:guid}", HandleAsync).AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    private static async Task<Results<Ok<UpdateListingResponse>, BadRequest<ErrorPayload>, JsonHttpResult<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>, UnauthorizedHttpResult>>
        HandleAsync(
            Guid id,
            UpdateListingRequest request,
            HttpContext context,
            ICommandHandler<UpdateListingCommand, UpdateListingResponse> handler,
            CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var sellerId))
            return TypedResults.Unauthorized();

        var command = new UpdateListingCommand(
            id,
            sellerId,
            request.Title,
            request.Category,
            request.Condition,
            request.AskingPrice,
            request.OriginalPrice,
            request.AgeInMonths);

        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Forbidden => TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden),
            ErrorType.NotFound => TypedResults.NotFound(payload),
            ErrorType.Conflict => TypedResults.Conflict(payload),   // reserved/sold or concurrent change
            _ => TypedResults.BadRequest(payload)                   // invalid data
        };
    }
}
