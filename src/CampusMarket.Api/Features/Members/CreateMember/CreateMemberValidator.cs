namespace CampusMarket.Api.Features.Members.CreateMember;

public static class CreateMemberValidator
{
    public static IReadOnlyList<string> Validate(CreateMemberCommand command)
        => MemberValidation.Validate(command.Name, command.Email);
}
