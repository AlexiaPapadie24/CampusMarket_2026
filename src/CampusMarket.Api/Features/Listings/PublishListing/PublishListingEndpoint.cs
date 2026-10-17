using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Listings.PublishListing;

public static class PublishListingEndpoint
{
    public static IEndpointRouteBuilder MapPublishListingEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/listings/{id:guid}/publish", async (
            Guid id,
            PublishListingRequest request,
            PublishListingHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new PublishListingCommand(id, request.SellerId);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult();
        });

        return app;
    }
}
