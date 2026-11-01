using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.GetMembers;

/// <summary>A member as returned by the GetMembers slice.</summary>
public sealed record MemberSummary(Guid Id, string Name, string Email)
{
    public static MemberSummary FromDomain(Member member)
        => new(member.Id, member.Name, member.Email.Value);
}
