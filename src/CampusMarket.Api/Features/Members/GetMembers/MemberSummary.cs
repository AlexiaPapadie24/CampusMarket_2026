using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Members.GetMembers;

/// <summary>A public member profile used to identify a listing seller.</summary>
public sealed record MemberSummary(Guid Id, string Name)
{
    public static MemberSummary FromDomain(Member member)
        => new(member.Id, member.Name);
}
