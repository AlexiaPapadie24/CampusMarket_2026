using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Members.CreateMember;

public static class CreateMemberEndpoint
{
    // POST /api/v1/members
    public static RouteGroupBuilder MapCreateMemberEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("", HandleAsync);
        return group;
    }

    private static async Task<Results<Created<CreateMemberResponse>, BadRequest<ErrorPayload>, Conflict<ErrorPayload>>>
        HandleAsync(
            CreateMemberRequest request,
            ICommandHandler<CreateMemberCommand, CreateMemberResponse> handler,
            CancellationToken cancellationToken)
    {
        var command = new CreateMemberCommand(request.Name, request.Email);
        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
        {
            return TypedResults.Created(
                ApiRoutes.For($"/members/{result.Value.Id}"),
                result.Value);
        }

        var error = result.Error!;
        var payload = new ErrorPayload(error.Code, error.Message);

        return error.Type switch
        {
            ErrorType.Conflict => TypedResults.Conflict(payload),
            _ => TypedResults.BadRequest(payload)
        };
    }
}
