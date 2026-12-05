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
}
