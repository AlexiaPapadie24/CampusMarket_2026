namespace CampusMarket.Api.Domain.Messages;

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetForListingAndMemberAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default);
    Task MarkConversationReadAsync(
        Guid listingId,
        Guid recipientId,
        Guid senderId,
        DateTimeOffset readAt,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetByListingAndMemberAsync(Guid listingId, Guid memberId, CancellationToken cancellationToken = default);
}