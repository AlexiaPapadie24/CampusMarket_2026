namespace CampusMarket.Api.Features.Members.UpdateMember;

public sealed record UpdateMemberCommand(Guid MemberId, string Name, string Email);
