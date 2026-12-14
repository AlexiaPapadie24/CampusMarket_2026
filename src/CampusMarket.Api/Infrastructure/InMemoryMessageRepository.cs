using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Messages;

namespace CampusMarket.Api.Infrastructure;

public sealed class InMemoryMessageRepository : IMessageRepository
{
    private readonly List<Message> _messages = [];
    private readonly Lock _gate = new();

    public Task AddAsync(Message message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _messages.Add(message);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Message>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Message> result = _messages
                .Where(m => m.ListingId == listingId)
                .OrderBy(m => m.SentAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Message>> GetForListingAndMemberAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Message> result = _messages
                .Where(message => message.ListingId == listingId &&
                                  (message.SenderId == memberId || message.RecipientId == memberId))
                .OrderBy(message => message.SentAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Message>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Message> result = _messages
                .Where(m => m.SenderId == memberId || m.RecipientId == memberId)
                .OrderBy(m => m.SentAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task MarkConversationReadAsync(
        Guid listingId,
        Guid recipientId,
        Guid senderId,
        DateTimeOffset readAt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            foreach (var message in _messages.Where(m =>
                         m.ListingId == listingId &&
                         m.RecipientId == recipientId &&
                         m.SenderId == senderId))
            {
                message.MarkAsRead(readAt);
            }
        }

        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<Message>> GetByListingAndMemberAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Message> result = _messages
            .Where(message => message.ListingId == listingId
                && (message.SenderId == memberId || message.RecipientId == memberId))
            .OrderBy(message => message.SentAt)
            .ToList();
        return Task.FromResult(result);
    }

}