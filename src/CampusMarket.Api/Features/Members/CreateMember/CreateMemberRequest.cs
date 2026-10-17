namespace CampusMarket.Api.Features.Members.CreateMember;

/// <summary>Body of POST /api/members.</summary>
public sealed record CreateMemberRequest(string Name, string Email);
