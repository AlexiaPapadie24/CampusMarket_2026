using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Features.Members.UpdateMember;

namespace CampusMarket.Api.Features.Members;

public static class MembersEndpoints
{
    public static IEndpointRouteBuilder MapMembersEndpoints(this IEndpointRouteBuilder app)
    {
        var members = app.MapGroup(ApiRoutes.For("/members"));
        members.MapCreateMemberEndpoint();
        members.MapGetMemberByIdEndpoint();
        members.MapGetMembersEndpoint();
        members.MapUpdateMemberEndpoint();
        members.MapDeleteMemberEndpoint();

        return app;
    }
}
