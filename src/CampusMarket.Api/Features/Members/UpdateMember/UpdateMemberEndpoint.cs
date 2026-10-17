using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    public static IEndpointRouteBuilder MapUpdateMemberEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/members/{id:guid}", async (
            Guid id,
            UpdateMemberRequest request,
            UpdateMemberHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateMemberCommand(id, request.Name, request.Email);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult();
        });

        return app;
    }
}
