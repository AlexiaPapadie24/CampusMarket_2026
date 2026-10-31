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

    public async Task<Result<UpdateMemberResponse>> HandleAsync(UpdateMemberCommand command, CancellationToken cancellationToken = default)
    {
        var errors = UpdateMemberValidator.Validate(command);
        if (errors.Count > 0)
            return Result<UpdateMemberResponse>.Failure(Error.Validation(string.Join(" ", errors)));

        var member = await _members.GetByIdAsync(command.MemberId, cancellationToken);
        if (!member.IsSuccess)
            return Result<UpdateMemberResponse>.Failure(member.Error!);

        // Email must stay unique (case-insensitive) across members.
        var owner = await _members.GetByEmailAsync(command.Email, cancellationToken);
        if (owner.IsSuccess && owner.Value.Id != command.MemberId)
            return Result<UpdateMemberResponse>.Failure(Error.Conflict(
                "Member.EmailExists",
                $"Email '{command.Email}' is already registered."));

        var updatedMember = member.Value.Update(command.Name, command.Email);
        if (!updatedMember.IsSuccess)
            return Result<UpdateMemberResponse>.Failure(updatedMember.Error!);

        var updated = await _members.UpdateAsync(member.Value, cancellationToken);
        if (!updated.IsSuccess)
            return Result<UpdateMemberResponse>.Failure(updated.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<UpdateMemberResponse>.Failure(saved.Error!);

        return Result<UpdateMemberResponse>.Success(UpdateMemberResponse.FromDomain(member.Value));
    }
}
