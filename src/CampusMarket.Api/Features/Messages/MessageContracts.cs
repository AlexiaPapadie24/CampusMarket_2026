namespace CampusMarket.Api.Features.Messages;

public sealed record SendMessageRequest(Guid? RecipientId, string Body);

public sealed record MessageResponse(
    Guid Id,
    Guid ListingId,
    Guid SenderId,
    Guid RecipientId,
    string Body,
    DateTimeOffset SentAt);

public sealed record MessageConversationResponse(
    Guid ListingId,
    string ListingTitle,
    Guid SellerId,
    Guid OtherMemberId,
    string OtherMemberName,
    string LastMessage,
    DateTimeOffset LastMessageAt,
    int UnreadCount);
