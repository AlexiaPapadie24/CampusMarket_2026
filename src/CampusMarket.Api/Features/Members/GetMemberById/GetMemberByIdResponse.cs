using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.GetMemberById;

/// <summary>Public member profile; account email is never exposed by the member directory.</summary>
public sealed record GetMemberByIdResponse(Guid Id, string Name)
{
    public static GetMemberByIdResponse FromDomain(Member member)
        => new(member.Id, member.Name);
}
