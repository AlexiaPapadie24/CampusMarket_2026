using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core <see cref="IMemberRepository"/>. Scoped and staged like <see cref="EfListingRepository"/>.
/// Email uniqueness is checked here (same <c>Member.EmailExists</c> result as InMemory) and enforced
/// again by the unique, case-insensitive database index; a race that reaches the index is mapped
/// by <see cref="EfUnitOfWork"/>.
/// </summary>
public sealed class EfMemberRepository : IMemberRepository
{
    private readonly AppDbContext _db;

    public EfMemberRepository(AppDbContext db) => _db = db;

    public async Task<Result> AddAsync(Member member, CancellationToken cancellationToken = default)
    {
        if (await EmailExistsAsync(member.Email, member.Id, cancellationToken))
            return Result.Failure(EfErrors.MemberEmailExists(member.Email.Value));

        if (await ExistsAsync(member.Id, cancellationToken))
            return Result.Failure(EfErrors.MemberDuplicateId(member.Id));

        _db.Members.Add(member);
        return Result.Success();
    }

    public async Task<Result<Member>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await FindLiveAsync(id, cancellationToken);

        return member is not null
            ? Result<Member>.Success(member)
            : Result<Member>.Failure(EfErrors.MemberNotFound(id));
    }

    public async Task<Result<Member>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        // Email.Create trims and lowercases exactly like the stored values. Text that is not a
        // valid email cannot match any stored member (InMemory also finds nothing).
        var parsed = Email.Create(email);
        if (!parsed.IsSuccess)
            return Result<Member>.Failure(EfErrors.MemberNotFoundByEmail(email));

        var needle = parsed.Value;

        await _db.Members.Where(m => m.Email == needle).LoadAsync(cancellationToken);
        var member = _db.Members.Local.FirstOrDefault(m => m.Email == needle);

        return member is not null
            ? Result<Member>.Success(member)
            : Result<Member>.Failure(EfErrors.MemberNotFoundByEmail(email));
    }

    public async Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _db.Members.LoadAsync(cancellationToken);
        return _db.Members.Local.ToList();
    }

    public async Task<Result> UpdateAsync(Member member, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(member.Id, cancellationToken);
        if (existing is null)
            return Result.Failure(EfErrors.MemberNotFound(member.Id));

        if (await EmailExistsAsync(member.Email, member.Id, cancellationToken))
            return Result.Failure(EfErrors.MemberEmailExists(member.Email.Value));

        if (!ReferenceEquals(existing, member))
            _db.Entry(existing).CurrentValues.SetValues(member);

        return Result.Success();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await FindLiveAsync(id, cancellationToken);
        if (existing is null)
            return false;

        _db.Members.Remove(existing);
        return true;
    }

    // True when another member (different id) already has this email. Matching rows are loaded
    // into the tracker first so the check also sees staged adds and in-memory edits, like InMemory.
    private async Task<bool> EmailExistsAsync(Email email, Guid exceptId, CancellationToken cancellationToken)
    {
        await _db.Members
            .Where(m => m.Id != exceptId && m.Email == email)
            .LoadAsync(cancellationToken);

        return _db.Members.Local.Any(m => m.Id != exceptId && m.Email == email);
    }

    private EntityEntry<Member>? FindTracked(Guid id)
        => _db.ChangeTracker.Entries<Member>().FirstOrDefault(e => e.Entity.Id == id);

    // A row staged for deletion still exists in the database until the unit of work commits.
    private async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
        => FindTracked(id) is not null
           || await _db.Members.AnyAsync(m => m.Id == id, cancellationToken);

    private async Task<Member?> FindLiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var tracked = FindTracked(id);
        if (tracked is not null)
            return tracked.State == EntityState.Deleted ? null : tracked.Entity;

        return await _db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }
}
