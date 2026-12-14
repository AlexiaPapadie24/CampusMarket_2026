using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Messages;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

public sealed class EfMessageRepository : IMessageRepository
{
    private readonly AppDbContext _db;

    public EfMessageRepository(AppDbContext db) => _db = db;

    public Task AddAsync(Message message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _db.Messages.Add(message);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Message>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var list = await _db.Messages
            .Where(m => m.ListingId == listingId)
            .ToListAsync(cancellationToken);

        return list.OrderBy(m => m.SentAt).ToList();
    }

    public async Task<IReadOnlyList<Message>> GetForListingAndMemberAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var messages = await _db.Messages
            .Where(message => message.ListingId == listingId &&
                              (message.SenderId == memberId || message.RecipientId == memberId))
            .ToListAsync(cancellationToken);

        return messages.OrderBy(message => message.SentAt).ToList();
    }

    public async Task<IReadOnlyList<Message>> GetByMemberIdAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        var messages = await _db.Messages
            .Where(m => m.SenderId == memberId || m.RecipientId == memberId)
            .ToListAsync(cancellationToken);

        return messages.OrderBy(message => message.SentAt).ToList();
    }

    public async Task MarkConversationReadAsync(
        Guid listingId,
        Guid recipientId,
        Guid senderId,
        DateTimeOffset readAt,
        CancellationToken cancellationToken = default)
    {
        var unreadMessages = await _db.Messages
            .Where(m =>
                m.ListingId == listingId &&
                m.RecipientId == recipientId &&
                m.SenderId == senderId &&
                m.ReadAt == null)
            .ToListAsync(cancellationToken);

        foreach (var message in unreadMessages)
            message.MarkAsRead(readAt);
    }
    public async Task<IReadOnlyList<Message>> GetByListingAndMemberAsync(
        Guid listingId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var messages = await _db.Messages
            .AsNoTracking()
            .Where(message => message.ListingId == listingId
                && (message.SenderId == memberId || message.RecipientId == memberId))
            .ToListAsync(cancellationToken);

        return messages
            .OrderBy(message => message.SentAt)
            .ToList();
    }

}