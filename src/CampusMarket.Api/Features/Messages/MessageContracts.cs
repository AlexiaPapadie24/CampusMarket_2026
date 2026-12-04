namespace CampusMarket.Api.Features.Messages;

public sealed record SendMessageRequest(Guid SenderId, Guid? RecipientId, string Body);

public sealed record MessageResponse(
    Guid Id,
    Guid ListingId,
    Guid SenderId,
    Guid RecipientId,
    string Body,
    DateTimeOffset SentAt);
