using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    public static IEndpointRouteBuilder MapCreateMemberEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/members", async (
            CreateMemberRequest request,
            CreateMemberHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateMemberCommand(request.Name, request.Email);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult(member =>
                Results.Created($"/api/members/{member.Id}", member));
        });

        return app;
    }
}
