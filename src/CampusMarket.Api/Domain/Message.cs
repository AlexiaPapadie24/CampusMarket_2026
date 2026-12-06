using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain;

/// <summary>
/// A direct message between a buyer and a seller about a specific listing.
/// </summary>
public class Message
{
    public const int MaxLength = 1000;

    public Guid Id { get; private set; }
    public Guid ListingId { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid RecipientId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private Message() { } // EF Core

    public static Result<Message> Create(
        Guid listingId,
        Guid senderId,
        Guid recipientId,
        string? body,
        DateTimeOffset sentAt)
    {
        if (listingId == Guid.Empty)
            return Result<Message>.Failure(Error.Validation("A listing id is required.", "Message.ListingRequired"));
        if (senderId == Guid.Empty)
            return Result<Message>.Failure(Error.Validation("A sender id is required.", "Message.SenderRequired"));
        if (recipientId == Guid.Empty)
            return Result<Message>.Failure(Error.Validation("A recipient id is required.", "Message.RecipientRequired"));
        if (senderId == recipientId)
            return Result<Message>.Failure(Error.Validation("You cannot send a message to yourself.", "Message.SelfChat"));

        var trimmed = body?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return Result<Message>.Failure(Error.Validation("Message text cannot be empty.", "Message.Empty"));
        if (trimmed.Length > MaxLength)
            return Result<Message>.Failure(Error.Validation($"Message cannot exceed {MaxLength} characters.", "Message.TooLong"));

        return Result<Message>.Success(new Message
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            SenderId = senderId,
            RecipientId = recipientId,
            Body = trimmed,
            SentAt = sentAt
        });
    }

    public void MarkAsRead(DateTimeOffset readAt)
    {
        ReadAt ??= readAt;
    }
}
