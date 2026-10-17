using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// Persistence abstraction for the Member aggregate.
/// Implemented in memory for now; EF Core + SQLite later (Infrastructure teammate).
/// </summary>
public interface IMemberRepository
{
    /// <summary>
    /// Adds a new member. A duplicate <see cref="Member.Id"/> is rejected and the email
    /// must be unique (case-insensitive), never overwritten.
    /// </summary>
    Task<Result> AddAsync(Member member, CancellationToken cancellationToken = default);

    Task<Result<Member>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<Member>> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Returns a snapshot of every member, never the live collection.</summary>
    Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces an existing member atomically. Fails cleanly when the id does not exist and
    /// keeps the email unique (case-insensitive).
    /// </summary>
    Task<Result> UpdateAsync(Member member, CancellationToken cancellationToken = default);

    /// <summary>Removes the member. Returns false when the id does not exist.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
