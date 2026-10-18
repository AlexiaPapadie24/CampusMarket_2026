using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Infrastructure;

namespace CampusMarket.Api.Features.Members.GetMembers;

public sealed class GetMembersHandler
{
    private readonly IMemberRepository _members;

    public GetMembersHandler(IMemberRepository members) => _members = members;

    public Task<IReadOnlyList<Member>> HandleAsync(
        GetMembersQuery query,
        CancellationToken cancellationToken = default)
        => _members.GetAllAsync(cancellationToken);
}
