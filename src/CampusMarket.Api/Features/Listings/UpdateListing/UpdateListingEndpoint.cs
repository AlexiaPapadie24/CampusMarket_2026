using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

public static class UpdateListingEndpoint
{
    // PUT /api/listings/{id}
    public static RouteGroupBuilder MapUpdateListingEndpoint(this RouteGroupBuilder group)
    {
        group.MapPut("{id:guid}", async (
            Guid id,
            UpdateListingRequest request,
            UpdateListingHandler handler,
            CancellationToken cancellationToken) =>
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

            return result.ToHttpResult();
        });

        return group;
    }
}
