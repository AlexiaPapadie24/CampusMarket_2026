using CampusMarket.Api.Features.Members.GetMembers;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class GetMembersHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly GetMembersHandler _handler;

    public GetMembersHandlerTests()
    {
        _handler = new GetMembersHandler(_members);
    }

    [Fact]
    public async Task Given_ExistingMembers_When_GettingAllMembers_Then_ReturnsFullMemberList()
    {
        // Arrange
        var ana = TestData.NewMember("Ana", "ana@campus.edu");
        var bob = TestData.NewMember("Bob", "bob@campus.edu");
        await _members.AddAsync(ana);
        await _members.AddAsync(bob);

        // Act
        var result = await _handler.HandleAsync(new GetMembersQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Should().Contain(m => m.Id == ana.Id && m.Name == ana.Name && m.Email == ana.Email.Value);
        result.Value.Should().Contain(m => m.Id == bob.Id && m.Name == bob.Name && m.Email == bob.Email.Value);
    }

    [Fact]
    public async Task Given_NoMembers_When_GettingAllMembers_Then_ReturnsEmptyList()
    {
        // Arrange & Act
        var result = await _handler.HandleAsync(new GetMembersQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }
}
