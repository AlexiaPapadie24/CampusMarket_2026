using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.GetMemberById;

/// <summary>Response of the GetMemberById slice.</summary>
public sealed record GetMemberByIdResponse(Guid Id, string Name, string Email)
{
    public static GetMemberByIdResponse FromDomain(Member member)
        => new(member.Id, member.Name, member.Email.Value);
}
