using CampusMarket.Api.Common;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core <see cref="IUnitOfWork"/>: commits the changes staged by the EF repositories in one
/// <c>SaveChangesAsync</c> (a single transaction). Scoped, sharing the request's
/// <see cref="AppDbContext"/> with the repositories.
/// </summary>
/// <remarks>
/// Expected failures become <see cref="Result"/> errors (<c>*.ConcurrencyConflict</c>,
/// <c>Member.EmailExists</c>, <c>*.DuplicateId</c>). A failed commit discards the staged changes so a
/// longer-lived scope is not poisoned by them; unexpected exceptions are not handled.
/// </remarks>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db) => _db = db;

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException exception)
            when (EfSaveErrorMapper.TryMapConcurrency(exception, out var concurrencyError))
        {
            _db.ChangeTracker.Clear();
            return Result.Failure(concurrencyError);
        }
        catch (DbUpdateException exception)
            when (EfSaveErrorMapper.TryMapConstraint(exception, out var constraintError))
        {
            _db.ChangeTracker.Clear();
            return Result.Failure(constraintError);
        }
    }
}
