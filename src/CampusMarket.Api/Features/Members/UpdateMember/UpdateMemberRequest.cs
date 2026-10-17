namespace CampusMarket.Api.Features.Members.UpdateMember;

/// <summary>Body of PUT /api/members/{id}.</summary>
public sealed record UpdateMemberRequest(string Name, string Email);
