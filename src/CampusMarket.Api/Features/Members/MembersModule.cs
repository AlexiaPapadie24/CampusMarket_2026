using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Members.CreateMember;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Features.Members.UpdateMember;

namespace CampusMarket.Api.Features.Members;

/// <summary>Registers every Members handler against its CQRS interface.</summary>
public static class MembersModule
{
    public static IServiceCollection AddMembersHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateMemberCommand, CreateMemberResponse>, CreateMemberHandler>();
        services.AddScoped<CreateMemberHandler>();

        services.AddScoped<IQueryHandler<GetMemberByIdQuery, GetMemberByIdResponse>, GetMemberByIdHandler>();
        services.AddScoped<GetMemberByIdHandler>();

        services.AddScoped<IQueryHandler<GetMembersQuery, IReadOnlyList<MemberSummary>>, GetMembersHandler>();
        services.AddScoped<GetMembersHandler>();

        services.AddScoped<UpdateMemberHandler>();
        services.AddScoped<DeleteMemberHandler>();

        return services;
    }
}
