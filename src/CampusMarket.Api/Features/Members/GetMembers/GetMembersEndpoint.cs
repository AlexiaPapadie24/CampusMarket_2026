using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    // GET /api/v1/members
    public static RouteGroupBuilder MapGetMembersEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync);
        return group;
    }

    private static async Task<Ok<IReadOnlyList<MemberSummary>>> HandleAsync(
        IQueryHandler<GetMembersQuery, IReadOnlyList<MemberSummary>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetMembersQuery();
        var result = await handler.HandleAsync(query, cancellationToken);

        return TypedResults.Ok(result.Value);
    }
}
