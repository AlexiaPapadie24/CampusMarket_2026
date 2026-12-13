using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    // GET /api/v1/listings/{id}
    public static RouteGroupBuilder MapGetListingByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{id:guid}", HandleAsync).AllowAnonymous();
        return group;
    }

    private static async Task<Results<Ok<GetListingByIdResponse>, NotFound<ErrorPayload>>> HandleAsync(
        [AsParameters] GetListingByIdRequest request,
        IQueryHandler<GetListingByIdQuery, GetListingByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetListingByIdQuery(request.Id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        return TypedResults.NotFound(new ErrorPayload(error.Code, error.Message));
    }
}
