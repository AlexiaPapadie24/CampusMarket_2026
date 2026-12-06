using System.Security.Claims;
using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.Api.Features.Messages;

public static class MessagesEndpoints
{
    public static IEndpointRouteBuilder MapMessagesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.For("/listings/{id:guid}/messages"))
            .RequireAuthorization()
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        group.MapGet("", GetMessagesAsync);
        group.MapPost("", SendMessageAsync);

        var conversations = app.MapGroup(ApiRoutes.For("/messages"))
            .RequireAuthorization();
        conversations.MapGet("/conversations", GetConversationsAsync);
        conversations.MapPost(
                "/conversations/{listingId:guid}/{otherMemberId:guid}/read",
                MarkConversationReadAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        return app;
    }

    private static async Task<IResult> GetMessagesAsync(
        Guid id,
        HttpContext context,
        MessagesHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetMemberId(context.User, out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.GetForListingAsync(id, memberId, cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> SendMessageAsync(
        Guid id,
        SendMessageRequest request,
        HttpContext context,
        MessagesHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetMemberId(context.User, out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.SendAsync(id, memberId, request, cancellationToken);
        return result.ToHttpResult(msg =>
            Results.Created(ApiRoutes.For($"/listings/{id}/messages/{msg.Id}"), msg));
    }

    private static async Task<IResult> GetConversationsAsync(
        HttpContext context,
        MessagesHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetMemberId(context.User, out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.GetConversationsAsync(memberId, cancellationToken);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> MarkConversationReadAsync(
        Guid listingId,
        Guid otherMemberId,
        HttpContext context,
        MessagesHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetMemberId(context.User, out var memberId))
            return TypedResults.Unauthorized();

        var result = await handler.MarkConversationReadAsync(
            listingId,
            memberId,
            otherMemberId,
            cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToHttpResult();
    }

    private static bool TryGetMemberId(ClaimsPrincipal principal, out Guid memberId)
        => Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out memberId);
}
