using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    // PUT /api/v1/listings/{id}
    public static RouteGroupBuilder MapUpdateListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPut("{id:guid}", HandleAsync);
        return group;
    }

    private static async Task<Results<Ok<UpdateListingResponse>, BadRequest<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            Guid id,
            UpdateListingRequest request,
            ICommandHandler<UpdateListingCommand, UpdateListingResponse> handler,
            CancellationToken cancellationToken)
    {
        var command = new UpdateListingCommand(
            id,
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
            ErrorType.NotFound => TypedResults.NotFound(payload),
            ErrorType.Conflict => TypedResults.Conflict(payload),   // reserved/sold or concurrent change
            _ => TypedResults.BadRequest(payload)                   // invalid data
        };
    }
}
