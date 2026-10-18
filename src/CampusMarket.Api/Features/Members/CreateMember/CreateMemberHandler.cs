using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Members.CreateMember;

public sealed class CreateMemberHandler
{
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;

    public CreateMemberHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    {
        _members = members;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Member>> HandleAsync(CreateMemberCommand command, CancellationToken cancellationToken = default)
    {
        var errors = CreateMemberValidator.Validate(command);
        if (errors.Count > 0)
            return Result<Member>.Failure(Error.Validation(string.Join(" ", errors)));

        // UC1 — email already registered → 409 Member.EmailExists.
        var existing = await _members.GetByEmailAsync(command.Email, cancellationToken);
        if (existing.IsSuccess)
            return Result<Member>.Failure(Error.Conflict(
                "Member.EmailExists",
                $"Email '{command.Email}' is already registered."));

        var created = Member.Create(command.Name, command.Email);
        if (!created.IsSuccess)
            return Result<Member>.Failure(created.Error!);

        var member = created.Value;

        var added = await _members.AddAsync(member, cancellationToken);
        if (!added.IsSuccess)
            return Result<Member>.Failure(added.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Member>.Failure(saved.Error!);

        return Result<Member>.Success(member);
    }
}
