namespace CampusMarket.Api.Features.Members.GetMembers;

public static class GetMembersEndpoint
{
    public static IEndpointRouteBuilder MapGetMembersEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("", async (
            GetMembersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetMembersQuery();
            var members = await handler.HandleAsync(query, cancellationToken);

            return Results.Ok(members);
        });

        return app;
    }
}
