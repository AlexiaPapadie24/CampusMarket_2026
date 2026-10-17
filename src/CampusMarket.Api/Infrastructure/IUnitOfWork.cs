using CampusMarket.Api.Common;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// Commits the changes staged by the repositories.
/// The in-memory implementation is a no-op that always succeeds; the EF Core implementation
/// (Infrastructure teammate) will call <c>DbContext.SaveChangesAsync</c> and translate
/// concurrency failures into a <see cref="Error"/>.
/// </summary>
public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}
