using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

public static class SuggestPriceEndpoint
{
    // POST /api/v1/listings/price-suggestion
    public static RouteGroupBuilder MapSuggestPriceEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("price-suggestion", HandleAsync).AllowAnonymous();
        return group;
    }

    private static async Task<Results<Ok<SuggestPriceResponse>, BadRequest<ErrorPayload>>> HandleAsync(
        SuggestPriceRequest request,
        IQueryHandler<SuggestPriceQuery, SuggestPriceResponse> handler,
        CancellationToken cancellationToken)
    {
        var query = new SuggestPriceQuery(
            request.Category,
            request.Condition,
            request.AgeInMonths,
            request.OriginalPrice);

        var result = await handler.HandleAsync(query, cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        return TypedResults.BadRequest(new ErrorPayload(error.Code, error.Message));
    }
}
