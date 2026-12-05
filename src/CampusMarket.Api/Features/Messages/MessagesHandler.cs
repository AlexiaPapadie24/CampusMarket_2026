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
        SendMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var listingResult = await _listings.GetByIdAsync(listingId, cancellationToken);
        if (!listingResult.IsSuccess)
            return Result<MessageResponse>.Failure(listingResult.Error!);

        var listing = listingResult.Value;

        var senderResult = await _members.GetByIdAsync(request.SenderId, cancellationToken);
        if (!senderResult.IsSuccess)
            return Result<MessageResponse>.Failure(Error.NotFound("Sender member was not found.", "Message.SenderNotFound"));

        var recipientId = request.SenderId == listing.SellerId
            ? request.RecipientId ?? Guid.Empty
            : listing.SellerId;

        if (recipientId == Guid.Empty)
            return Result<MessageResponse>.Failure(Error.Validation("Please choose which buyer you are replying to.", "Message.RecipientRequired"));

        var recipientResult = await _members.GetByIdAsync(recipientId, cancellationToken);
        if (!recipientResult.IsSuccess)
            return Result<MessageResponse>.Failure(Error.NotFound("Recipient member was not found.", "Message.RecipientNotFound"));

        var created = Message.Create(listingId, request.SenderId, recipientId, request.Body, _clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<MessageResponse>.Failure(created.Error!);

        var msg = created.Value;
        await _messages.AddAsync(msg, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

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

    private static MessageResponse ToResponse(Message m)
        => new(m.Id, m.ListingId, m.SenderId, m.RecipientId, m.Body, m.SentAt);
}
