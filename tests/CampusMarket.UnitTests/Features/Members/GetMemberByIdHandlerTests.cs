using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.GetMemberById;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class GetMemberByIdHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly GetMemberByIdHandler _handler;

    public GetMemberByIdHandlerTests()
    {
        _handler = new GetMemberByIdHandler(_members);
    }

    [Fact]
    public async Task Given_ExistingMember_When_GettingById_Then_ReturnsMemberData()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        // Act
        var result = await _handler.HandleAsync(new GetMemberByIdQuery(member.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(member.Id);
        result.Value.Name.Should().Be(member.Name);
        result.Value.Email.Should().Be(member.Email.Value);
    }

    [Fact]
    public async Task Given_NonExistentMember_When_GettingById_Then_ReturnsNotFoundError()
    {
        // Arrange
        var query = new GetMemberByIdQuery(Guid.NewGuid());

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Given_EmptyGuid_When_GettingById_Then_ReturnsValidationError()
    {
        // Arrange
        var query = new GetMemberByIdQuery(Guid.Empty);

        // Act
        var result = await _handler.HandleAsync(query);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Member.IdRequired");
    }
}
