namespace CampusMarket.Api.Features.Members.UpdateMember;

public static class UpdateMemberValidator
{
    /// <summary>Reuses the exact same rules as CreateMember through <see cref="MemberValidation"/>.</summary>
    public static IReadOnlyList<string> Validate(UpdateMemberCommand command)
        => MemberValidation.Validate(command.Name, command.Email);
}
