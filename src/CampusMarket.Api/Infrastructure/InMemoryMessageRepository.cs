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
}
