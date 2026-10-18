using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;

    // GET /api/listings?category=&minPrice=&maxPrice=&page=&pageSize=
    public static RouteGroupBuilder MapGetListingsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync);
        return group;
    }

    private static async Task<Ok<GetListingsResponse>> HandleAsync(
        [AsParameters] GetListingsRequest request,
        GetListingsHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetListingsQuery(
            request.Category,
            request.MinPrice,
            request.MaxPrice,
            request.Page ?? DefaultPage,
            request.PageSize ?? DefaultPageSize);

        var result = await handler.HandleAsync(query, cancellationToken);

        // An empty page is still a valid answer, so this slice always returns 200.
        return TypedResults.Ok(GetListingsResponse.FromResult(result));
    }
}
