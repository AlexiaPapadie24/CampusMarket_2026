using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    public static IEndpointRouteBuilder MapGetListingByIdEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/listings/{id:guid}", async (
            Guid id,
            GetListingByIdHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetListingByIdQuery(id);
            var result = await handler.HandleAsync(query, cancellationToken);

            return result.ToHttpResult();
        });

        return app;
    }
}
