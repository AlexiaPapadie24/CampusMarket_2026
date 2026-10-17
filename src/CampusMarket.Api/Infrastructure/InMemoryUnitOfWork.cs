using CampusMarket.Api.Common;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// No-op <see cref="IUnitOfWork"/>: the in-memory repositories persist immediately,
/// so there is nothing to commit.
/// </summary>
public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Success());
}
