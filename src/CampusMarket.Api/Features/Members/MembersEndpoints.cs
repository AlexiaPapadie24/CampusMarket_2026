using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Features.Members.UpdateMember;

namespace CampusMarket.Api.Features.Members;

/// <summary>
/// Endpoint group for the Members resource. Every route inside the group
/// starts with <see cref="ApiRoutes.Prefix"/>/members, so each slice only declares its relative route.
/// </summary>
public static class MembersEndpoints
{
    public static IEndpointRouteBuilder MapMembersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.For("/members"))
                       .WithTags("Members");

        group.MapCreateMemberEndpoint();    // POST   /api/v1/members
        group.MapGetMembersEndpoint();      // GET    /api/v1/members
        group.MapGetMemberByIdEndpoint();   // GET    /api/v1/members/{id}
        group.MapUpdateMemberEndpoint();    // PUT    /api/v1/members/{id}
        group.MapDeleteMemberEndpoint();    // DELETE /api/v1/members/{id}

        return app;
    }
}
