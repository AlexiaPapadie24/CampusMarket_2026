using CampusMarket.Api.Common;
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

    // The board is public. With sellerId the answer also holds drafts, so only that seller,
    // signed in, may ask for it: no session -> 401, another member -> 403.
    // The handler itself cannot fail: an empty page is still a valid answer.
    private static async Task<Results<Ok<GetListingsResponse>, UnauthorizedHttpResult, JsonHttpResult<ErrorPayload>>> HandleAsync(
        [AsParameters] GetListingsRequest request,
        HttpContext context,
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        CancellationToken cancellationToken)
    {
        if (request.SellerId is not null)
        {
            if (!context.User.TryGetMemberId(out var memberId))
                return TypedResults.Unauthorized();

            if (memberId != request.SellerId)
                return TypedResults.Json(
                    new ErrorPayload("Listing.NotOwner", "You can only see the full stall of your own listings."),
                    statusCode: StatusCodes.Status403Forbidden);
        }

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
