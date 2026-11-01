using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.Members;

namespace CampusMarket.Api.Features.Members.GetMemberById;

public sealed class GetMemberByIdHandler
{
    private readonly IMemberRepository _members;

    public GetMemberByIdHandler(IMemberRepository members) => _members = members;

    public async Task<Result<GetMemberByIdResponse>> HandleAsync(
        GetMemberByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(query.MemberId, cancellationToken);

        return member.IsSuccess
            ? Result<GetMemberByIdResponse>.Success(GetMemberByIdResponse.FromDomain(member.Value))
            : Result<GetMemberByIdResponse>.Failure(member.Error!);
    }
}
