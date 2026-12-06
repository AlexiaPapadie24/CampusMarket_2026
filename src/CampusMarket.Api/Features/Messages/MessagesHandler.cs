using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Messages;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Messages;

public sealed class MessagesHandler
{
    private readonly IListingRepository _listings;
    private readonly IMemberRepository _members;
    private readonly IMessageRepository _messages;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;

    public MessagesHandler(
        IListingRepository listings,
        IMemberRepository members,
        IMessageRepository messages,
        IUnitOfWork unitOfWork,
        TimeProvider clock)
    {
        _listings = listings;
        _members = members;
        _messages = messages;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<MessageResponse>> SendAsync(
        Guid listingId,
        Guid senderId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var listingResult = await _listings.GetByIdAsync(listingId, cancellationToken);
        if (!listingResult.IsSuccess)
            return Result<MessageResponse>.Failure(listingResult.Error!);

        var listing = listingResult.Value;

        var senderResult = await _members.GetByIdAsync(senderId, cancellationToken);
        if (!senderResult.IsSuccess)
            return Result<MessageResponse>.Failure(Error.NotFound("Message.SenderNotFound", "Sender member was not found."));

        var recipientId = senderId == listing.SellerId
            ? request.RecipientId ?? Guid.Empty
            : listing.SellerId;

        if (recipientId == Guid.Empty)
            return Result<MessageResponse>.Failure(Error.Validation("Please choose which buyer you are replying to.", "Message.RecipientRequired"));

        var recipientResult = await _members.GetByIdAsync(recipientId, cancellationToken);
        if (!recipientResult.IsSuccess)
            return Result<MessageResponse>.Failure(Error.NotFound("Message.RecipientNotFound", "Recipient member was not found."));

        var created = Message.Create(listingId, senderId, recipientId, request.Body, _clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<MessageResponse>.Failure(created.Error!);

        var msg = created.Value;
        await _messages.AddAsync(msg, cancellationToken);
        var saveResult = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saveResult.IsSuccess)
            return Result<MessageResponse>.Failure(saveResult.Error!);

        return Result<MessageResponse>.Success(ToResponse(msg));
    }

    public async Task<Result<IReadOnlyList<MessageResponse>>> GetForListingAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var listingResult = await _listings.GetByIdAsync(listingId, cancellationToken);
        if (!listingResult.IsSuccess)
            return Result<IReadOnlyList<MessageResponse>>.Failure(listingResult.Error!);

        if (memberId == Guid.Empty)
            return Result<IReadOnlyList<MessageResponse>>.Failure(Error.Validation("Sign in to view messages.", "Message.MemberRequired"));

        var all = await _messages.GetByListingIdAsync(listingId, cancellationToken);
        var visible = all
            .Where(m => m.SenderId == memberId || m.RecipientId == memberId)
            .Select(ToResponse)
            .ToList();

        return Result<IReadOnlyList<MessageResponse>>.Success(visible);
    }

    public async Task<Result<IReadOnlyList<MessageConversationResponse>>> GetConversationsAsync(
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        if (memberId == Guid.Empty)
        {
            return Result<IReadOnlyList<MessageConversationResponse>>.Failure(
                Error.Validation("Sign in to view messages.", "Message.MemberRequired"));
        }

        var messages = await _messages.GetByMemberIdAsync(memberId, cancellationToken);
        var conversations = new List<MessageConversationResponse>();

        var groups = messages.GroupBy(message => new
        {
            message.ListingId,
            OtherMemberId = message.SenderId == memberId ? message.RecipientId : message.SenderId
        });

        foreach (var group in groups)
        {
            var listingResult = await _listings.GetByIdAsync(group.Key.ListingId, cancellationToken);
            if (!listingResult.IsSuccess)
                return Result<IReadOnlyList<MessageConversationResponse>>.Failure(listingResult.Error!);

            var memberResult = await _members.GetByIdAsync(group.Key.OtherMemberId, cancellationToken);
            if (!memberResult.IsSuccess)
                return Result<IReadOnlyList<MessageConversationResponse>>.Failure(memberResult.Error!);

            var latestMessage = group.MaxBy(message => message.SentAt)!;
            conversations.Add(new MessageConversationResponse(
                group.Key.ListingId,
                listingResult.Value.Title,
                listingResult.Value.SellerId,
                group.Key.OtherMemberId,
                memberResult.Value.Name,
                latestMessage.Body,
                latestMessage.SentAt,
                group.Count(message => message.RecipientId == memberId && message.ReadAt is null)));
        }

        return Result<IReadOnlyList<MessageConversationResponse>>.Success(
            conversations.OrderByDescending(conversation => conversation.LastMessageAt).ToList());
    }

    public async Task<Result> MarkConversationReadAsync(
        Guid listingId,
        Guid memberId,
        Guid otherMemberId,
        CancellationToken cancellationToken = default)
    {
        if (memberId == Guid.Empty || otherMemberId == Guid.Empty || memberId == otherMemberId)
        {
            return Result.Failure(
                Error.Validation("A valid conversation participant is required.", "Message.ConversationParticipantRequired"));
        }

        var listingResult = await _listings.GetByIdAsync(listingId, cancellationToken);
        if (!listingResult.IsSuccess)
            return Result.Failure(listingResult.Error!);

        var messages = await _messages.GetByListingIdAsync(listingId, cancellationToken);
        var conversationExists = messages.Any(message =>
            (message.SenderId == memberId && message.RecipientId == otherMemberId) ||
            (message.SenderId == otherMemberId && message.RecipientId == memberId));

        if (!conversationExists)
        {
            return Result.Failure(
                Error.NotFound("Message.ConversationNotFound", "The conversation could not be found."));
        }

        await _messages.MarkConversationReadAsync(
            listingId,
            memberId,
            otherMemberId,
            _clock.GetUtcNow(),
            cancellationToken);

        return await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static MessageResponse ToResponse(Message m)
        => new(m.Id, m.ListingId, m.SenderId, m.RecipientId, m.Body, m.SentAt);
}
