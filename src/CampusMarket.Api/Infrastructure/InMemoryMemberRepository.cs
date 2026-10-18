using System.Collections.Concurrent;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;

namespace CampusMarket.Api.Infrastructure;

/// <summary>
/// In-memory <see cref="IMemberRepository"/> backed by a <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// Enforces the unique, case-insensitive email on Add and Update. Registered as a singleton.
/// </summary>
public sealed class InMemoryMemberRepository : IMemberRepository
{
    private readonly ConcurrentDictionary<Guid, Member> _members = new();

    public Task<Result> AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        if (EmailExists(member.Email.Value, exceptId: member.Id))
            return Task.FromResult(Result.Failure(Error.Conflict(
                "Member.EmailExists",
                $"Email '{member.Email}' is already registered.")));

        return Task.FromResult(_members.TryAdd(member.Id, member)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Member.DuplicateId",
                $"A member with id '{member.Id}' already exists.")));
    }

    public Task<Result<Member>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.TryGetValue(id, out var member)
            ? Result<Member>.Success(member)
            : Result<Member>.Failure(Error.NotFound(
                "Member.NotFound",
                $"Member '{id}' was not found.")));

    public Task<Result<Member>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var member = _members.Values.FirstOrDefault(m =>
            string.Equals(m.Email.Value, email.Trim(), StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(member is not null
            ? Result<Member>.Success(member)
            : Result<Member>.Failure(Error.NotFound(
                "Member.NotFound",
                $"Member with email '{email}' was not found.")));
    }

    public Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Member>>(_members.Values.ToList());

    public Task<Result> UpdateAsync(Member member, CancellationToken cancellationToken = default)
    {
        if (!_members.TryGetValue(member.Id, out var existing))
            return Task.FromResult(Result.Failure(Error.NotFound(
                "Member.NotFound",
                $"Member '{member.Id}' was not found.")));

        if (EmailExists(member.Email.Value, exceptId: member.Id))
            return Task.FromResult(Result.Failure(Error.Conflict(
                "Member.EmailExists",
                $"Email '{member.Email}' is already registered.")));

        return Task.FromResult(_members.TryUpdate(member.Id, member, existing)
            ? Result.Success()
            : Result.Failure(Error.Conflict(
                "Member.ConcurrencyConflict",
                $"Member '{member.Id}' was modified by another operation.")));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_members.TryRemove(id, out _));

    private bool EmailExists(string email, Guid exceptId)
        => _members.Values.Any(m =>
            m.Id != exceptId &&
            string.Equals(m.Email.Value, email.Trim(), StringComparison.OrdinalIgnoreCase));
}
