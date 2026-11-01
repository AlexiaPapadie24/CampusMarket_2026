using CampusMarket.Api.Domain.Members;

namespace CampusMarket.Api.Features.Members.GetMembers;

public sealed class GetMembersHandler
{
    private readonly IMemberRepository _members;

    public GetMembersHandler(IMemberRepository members) => _members = members;

    public async Task<IReadOnlyList<MemberSummary>> HandleAsync(
        GetMembersQuery query,
        CancellationToken cancellationToken = default)
    {
        var members = await _members.GetAllAsync(cancellationToken);

        return members.Select(MemberSummary.FromDomain).ToList();
    }
}
