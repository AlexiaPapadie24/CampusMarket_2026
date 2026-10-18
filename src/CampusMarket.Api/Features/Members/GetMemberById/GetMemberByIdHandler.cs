using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Members.GetMemberById;

public sealed class GetMemberByIdHandler
{
    private readonly IMemberRepository _members;

    public GetMemberByIdHandler(IMemberRepository members) => _members = members;

    public Task<Result<Member>> HandleAsync(
        GetMemberByIdQuery query,
        CancellationToken cancellationToken = default)
        => _members.GetByIdAsync(query.MemberId, cancellationToken);
}
