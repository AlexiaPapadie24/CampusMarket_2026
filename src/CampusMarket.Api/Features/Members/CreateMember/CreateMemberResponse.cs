using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.CreateMember;

/// <summary>Response of the CreateMember slice.</summary>
public sealed record CreateMemberResponse(Guid Id, string Name, string Email)
{
    public static CreateMemberResponse FromDomain(Member member)
        => new(member.Id, member.Name, member.Email.Value);
}
