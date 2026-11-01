using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain.Members;

namespace CampusMarket.Api.Features.Members.GetMembers;

public sealed class GetMembersHandler : IQueryHandler<GetMembersQuery, IReadOnlyList<MemberSummary>>
{
    private readonly IMemberRepository _members;

    public GetMembersHandler(IMemberRepository members) => _members = members;

    public async Task<Result<IReadOnlyList<MemberSummary>>> HandleAsync(
        GetMembersQuery query,
        CancellationToken cancellationToken = default)
    {
        var members = await _members.GetAllAsync(cancellationToken);
        var summaries = members.Select(MemberSummary.FromDomain).ToList();

        return Result<IReadOnlyList<MemberSummary>>.Success(summaries);
    }
}
