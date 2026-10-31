using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.DeleteMember;

public static class DeleteMemberEndpoint
{
    // DELETE /api/v1/members/{id}
    public static RouteGroupBuilder MapDeleteMemberEndpoint(this RouteGroupBuilder group)
    {
        group.MapDelete("{id:guid}", async (
            Guid id,
            DeleteMemberHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new DeleteMemberCommand(id);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result is { IsSuccess: true }
                ? Results.NoContent()
                : result.Error!.ToHttpResult();
        });

        return group;
    }
}
