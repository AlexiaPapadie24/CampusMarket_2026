using CampusMarket.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Api.Features.Messages;

public static class MessagesEndpoints
{
    public static IEndpointRouteBuilder MapMessagesEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.For("/listings/{id:guid}/messages"), async (
            Guid id,
            [FromQuery] Guid memberId,
            MessagesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetForListingAsync(id, memberId, cancellationToken);
            return result.ToHttpResult(Results.Ok);
        });

        app.MapPost(ApiRoutes.For("/listings/{id:guid}/messages"), async (
            Guid id,
            SendMessageRequest request,
            MessagesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.SendAsync(id, request, cancellationToken);
            return result.ToHttpResult(msg =>
                Results.Created(ApiRoutes.For($"/listings/{id}/messages/{msg.Id}"), msg));
        });

        return app;
    }
}
