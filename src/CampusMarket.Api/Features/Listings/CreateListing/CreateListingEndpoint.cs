using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    public static IEndpointRouteBuilder MapCreateListingEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/listings", async (
            CreateListingRequest request,
            CreateListingHandler handler,
            CancellationToken cancellationToken) =>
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

            return result.ToHttpResult(listing =>
                Results.Created($"/api/listings/{listing.Id}", listing));
        });

        return app;
    }
}
