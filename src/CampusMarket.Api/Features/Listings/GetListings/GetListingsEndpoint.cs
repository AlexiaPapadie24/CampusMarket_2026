using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    public static IEndpointRouteBuilder MapGetListingsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/listings", async (
            GetListingsHandler handler,
            CancellationToken cancellationToken,
            Category? category = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            int page = 1,
            int pageSize = 20) =>
        {
            var query = new GetListingsQuery(category, minPrice, maxPrice, page, pageSize);
            var result = await handler.HandleAsync(query, cancellationToken);

            return Results.Ok(result);
        });

        return app;
    }
}
