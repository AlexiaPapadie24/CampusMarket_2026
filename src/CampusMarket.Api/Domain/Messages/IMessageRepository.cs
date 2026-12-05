namespace CampusMarket.Api.Domain.Messages;

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);
}
