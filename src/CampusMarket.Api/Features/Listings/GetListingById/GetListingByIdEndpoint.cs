using CampusMarket.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.GetListingById;

public static class GetListingByIdEndpoint
{
    // GET /api/listings/{id}
    public static RouteGroupBuilder MapGetListingByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{id:guid}", HandleAsync);
        return group;
    }

    private static async Task<Results<Ok<GetListingByIdResponse>, NotFound<ErrorPayload>>> HandleAsync(
        [AsParameters] GetListingByIdRequest request,
        GetListingByIdHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetListingByIdQuery(request.Id);
        var result = await handler.HandleAsync(query, cancellationToken);

        if (!result.IsSuccess)
            return TypedResults.NotFound(new ErrorPayload(result.Error!.Code, result.Error.Message));

        return TypedResults.Ok(GetListingByIdResponse.FromDomain(result.Value));
    }
}
