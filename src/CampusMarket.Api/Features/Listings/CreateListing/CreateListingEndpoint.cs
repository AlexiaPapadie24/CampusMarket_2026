using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    // POST /api/v1/listings
    public static RouteGroupBuilder MapCreateListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("", HandleAsync);
        return group;
    }

    private static async Task<Results<Created<CreateListingResponse>, BadRequest<ErrorPayload>, NotFound<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            CreateListingRequest request,
            ICommandHandler<CreateListingCommand, CreateListingResponse> handler,
            CancellationToken cancellationToken)
    {
        var command = new CreateListingCommand(
            request.SellerId,
            request.Title,
            request.Category,
            request.Condition,
            request.OriginalPrice,
            request.AskingPrice,
            request.AgeInMonths);

        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Created(ApiRoutes.For($"/listings/{result.Value.Id}"), result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(payload),   // seller does not exist
            ErrorType.Conflict => TypedResults.Conflict(payload),   // duplicate id
            _ => TypedResults.BadRequest(payload)                   // invalid data
        };
    }
}
