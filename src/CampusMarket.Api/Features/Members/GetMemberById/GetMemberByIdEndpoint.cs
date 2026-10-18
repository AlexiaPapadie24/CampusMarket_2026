using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.GetMemberById;

public static class GetMemberByIdEndpoint
{
    public static IEndpointRouteBuilder MapGetMemberByIdEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}", async (
            Guid id,
            GetMemberByIdHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetMemberByIdQuery(id);
            var result = await handler.HandleAsync(query, cancellationToken);

            return result.ToHttpResult();
        });

        return app;
    }
}
