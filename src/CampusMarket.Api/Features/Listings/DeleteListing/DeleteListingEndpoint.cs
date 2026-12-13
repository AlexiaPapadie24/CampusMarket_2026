using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.DeleteListing;

public static class DeleteListingEndpoint
{
    // DELETE /api/v1/listings/{id}
    public static RouteGroupBuilder MapDeleteListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapDelete("{id:guid}", HandleAsync).AddEndpointFilter<AntiforgeryEndpointFilter>();
        return group;
    }

    private static async Task<Results<NoContent, NotFound<ErrorPayload>, Conflict<ErrorPayload>, JsonHttpResult<ErrorPayload>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        HttpContext context,
        ICommandHandler<DeleteListingCommand> handler,
        CancellationToken cancellationToken)
    {
        if (!context.User.TryGetMemberId(out var sellerId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new DeleteListingCommand(id, sellerId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Forbidden => TypedResults.Json(payload, statusCode: StatusCodes.Status403Forbidden),
            ErrorType.Conflict => TypedResults.Conflict(payload),   // reserved or sold listing
            _ => TypedResults.NotFound(payload)
        };
    }
}
