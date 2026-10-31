using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.UpdateMember;

/// <summary>Response of the UpdateMember slice.</summary>
public sealed record UpdateMemberResponse(Guid Id, string Name, string Email)
{
    public static UpdateMemberResponse FromDomain(Member member)
        => new(member.Id, member.Name, member.Email.Value);
}
