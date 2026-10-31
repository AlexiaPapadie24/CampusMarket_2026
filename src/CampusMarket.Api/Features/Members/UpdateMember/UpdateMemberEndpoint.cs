using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.UpdateMember;

public static class UpdateMemberEndpoint
{
    // PUT /api/v1/members/{id}
    public static RouteGroupBuilder MapUpdateMemberEndpoint(this RouteGroupBuilder group)
    {
        group.MapPut("{id:guid}", async (
            Guid id,
            UpdateMemberRequest request,
            UpdateMemberHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateMemberCommand(id, request.Name, request.Email);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult();
        });

        return group;
    }
}
