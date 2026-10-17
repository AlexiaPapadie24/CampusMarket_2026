using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Listings.DeleteListing;

public static class DeleteListingEndpoint
{
    public static IEndpointRouteBuilder MapDeleteListingEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/listings/{id:guid}", async (
            Guid id,
            DeleteListingHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteListingCommand(id);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result is { IsSuccess: true }
                ? Results.NoContent()
                : result.Error!.ToHttpResult();
        });

        return app;
    }
}
