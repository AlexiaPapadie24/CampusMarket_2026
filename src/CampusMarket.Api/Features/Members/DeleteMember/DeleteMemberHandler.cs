using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Members.DeleteMember;

public sealed class DeleteMemberHandler
{
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMemberHandler(IMemberRepository members, IUnitOfWork unitOfWork)
    {
        _members = members;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(DeleteMemberCommand command, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(command.MemberId, cancellationToken);
        if (!member.IsSuccess)
            return Result.Failure(member.Error!);

        var deleted = await _members.DeleteAsync(command.MemberId, cancellationToken);
        if (!deleted)
            return Result.Failure(Error.NotFound(
                "Member.NotFound",
                $"Member '{command.MemberId}' was not found."));

        return await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
