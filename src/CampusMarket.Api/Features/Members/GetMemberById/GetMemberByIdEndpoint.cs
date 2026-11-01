using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Members.GetMemberById;

public static class GetMemberByIdEndpoint
{
    // GET /api/v1/members/{id}
    public static RouteGroupBuilder MapGetMemberByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{id:guid}", HandleAsync);
        return group;
    }

    private static async Task<Results<Ok<GetMemberByIdResponse>, NotFound<ErrorPayload>, BadRequest<ErrorPayload>>>
        HandleAsync(
            Guid id,
            IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse> handler,
            CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMemberByIdQuery(id), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(payload),
            _ => TypedResults.BadRequest(payload)
        };
    }
}
