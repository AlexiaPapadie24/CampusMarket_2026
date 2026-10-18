using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class GetMembersHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly GetMembersHandler _handler;

    public GetMembersHandlerTests()
    {
        _handler = new GetMembersHandler(_members);
    }

    [Fact]
    public async Task HandleAsync_ReturnsMembers_WhenMembersExist()
    {
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        var result = await _handler.HandleAsync(new GetMembersQuery());

        Assert.Equal(2, result.Count);
        Assert.Contains(result, member =>
            member.Id == ana.Id &&
            member.Name == ana.Name &&
            member.Email.Value == ana.Email.Value);
        Assert.Contains(result, member =>
            member.Id == bob.Id &&
            member.Name == bob.Name &&
            member.Email.Value == bob.Email.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsEmptyCollection_WhenNoMembersExist()
    {
        var result = await _handler.HandleAsync(new GetMembersQuery());

        Assert.Empty(result);
    }
}
