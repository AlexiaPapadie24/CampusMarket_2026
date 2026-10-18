using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Members.UpdateMember;

public sealed class UpdateMemberHandler
{
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMemberHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    {
        _members = members;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Member>> HandleAsync(UpdateMemberCommand command, CancellationToken cancellationToken = default)
    {
        var errors = UpdateMemberValidator.Validate(command);
        if (errors.Count > 0)
            return Result<Member>.Failure(Error.Validation(string.Join(" ", errors)));

        var member = await _members.GetByIdAsync(command.MemberId, cancellationToken);
        if (!member.IsSuccess)
            return member;

        // Email must stay unique (case-insensitive) across members.
        var owner = await _members.GetByEmailAsync(command.Email, cancellationToken);
        if (owner.IsSuccess && owner.Value.Id != command.MemberId)
            return Result<Member>.Failure(Error.Conflict(
                "Member.EmailExists",
                $"Email '{command.Email}' is already registered."));

        member.Value.Update(command.Name, command.Email);

        var updated = await _members.UpdateAsync(member.Value, cancellationToken);
        if (!updated.IsSuccess)
            return Result<Member>.Failure(updated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Member>.Failure(saved.Error!);

        return Result<Member>.Success(member.Value);
    }
}
