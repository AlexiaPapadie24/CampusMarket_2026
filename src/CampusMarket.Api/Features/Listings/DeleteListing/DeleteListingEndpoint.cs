using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.DeleteListing;

public static class DeleteListingEndpoint
{
    // DELETE /api/v1/listings/{id}
    public static RouteGroupBuilder MapDeleteListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapDelete("{id:guid}", HandleAsync);
        return group;
    }

    private static async Task<Results<NoContent, NotFound<ErrorPayload>, Conflict<ErrorPayload>>> HandleAsync(
        Guid id,
        ICommandHandler<DeleteListingCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteListingCommand(id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Conflict => TypedResults.Conflict(payload),   // reserved or sold listing
            _ => TypedResults.NotFound(payload)
        };
    }
}
