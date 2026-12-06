using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;

    // GET /api/v1/listings?category=&minPrice=&maxPrice=&search=&sort=&page=&pageSize=&sellerId=
    public static RouteGroupBuilder MapGetListingsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync);
        return group;
    }

    // The handler cannot fail: an empty page is still a valid answer, so the only response is 200.
    private static async Task<Ok<GetListingsResponse>> HandleAsync(
        [AsParameters] GetListingsRequest request,
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetListingsQuery(
            request.Category,
            request.MinPrice,
            request.MaxPrice,
            request.Page ?? DefaultPage,
            request.PageSize ?? DefaultPageSize,
            request.SellerId,
            request.Search,
            request.Sort);

        var result = await handler.HandleAsync(query, cancellationToken);
        return TypedResults.Ok(result.Value);
    }
}
