using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.GetListings;

public static class GetListingsEndpoint
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;

    // GET /api/v1/listings?category=&minPrice=&maxPrice=&search=&sort=&page=&pageSize=&sellerId=
    // Public without sellerId. The seller filter exposes drafts, so it requires the owner's session.
    public static RouteGroupBuilder MapGetListingsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync).AllowAnonymous();
        return group;
    }

    private static async Task<Results<Ok<GetListingsResponse>, UnauthorizedHttpResult, JsonHttpResult<ErrorPayload>>> HandleAsync(
        [AsParameters] GetListingsRequest request,
        HttpContext context,
        IQueryHandler<GetListingsQuery, GetListingsResponse> handler,
        CancellationToken cancellationToken)
    {
        if (request.SellerId is { } sellerId)
        {
            if (!context.User.TryGetMemberId(out var currentMemberId))
                return TypedResults.Unauthorized();

            if (currentMemberId != sellerId)
            {
                return TypedResults.Json(
                    new ErrorPayload("Listing.NotOwner", "You can only list your own listings."),
                    statusCode: StatusCodes.Status403Forbidden);
            }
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
