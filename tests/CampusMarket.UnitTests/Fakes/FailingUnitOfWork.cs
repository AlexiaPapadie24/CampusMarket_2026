using CampusMarket.Api.Common;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.UnitTests.Fakes;

/// <summary>
/// Unit of work that fails the commit. Used only to reach the handler branch that maps
/// <c>SaveChangesAsync</c> failures, which the real in-memory unit of work never produces.
/// </summary>
internal sealed class FailingUnitOfWork(Error error) : IUnitOfWork
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Result.Failure(error));
}
