using CampusMarket.Api.Common;

namespace CampusMarket.Api.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    // POST /api/v1/members
    public static IEndpointRouteBuilder MapCreateMemberEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("", async (
            CreateMemberRequest request,
            CreateMemberHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateMemberCommand(request.Name, request.Email);
            var result = await handler.HandleAsync(command, cancellationToken);

            return result.ToHttpResult(member =>
                Results.Created(ApiRoutes.For($"/members/{member.Id}"), member));
        });

        return app;
    }
}
