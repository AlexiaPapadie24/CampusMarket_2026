using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public sealed class DeleteMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly DeleteMemberHandler _handler;

    public DeleteMemberHandlerTests()
    {
        _handler = new DeleteMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task Given_ExistingMember_When_DeletingMember_Then_DeletesMemberSuccessfully()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        // Act
        var result = await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        var stored = await _members.GetByIdAsync(member.Id);
        stored.IsSuccess.Should().BeFalse();
        stored.Error!.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Given_AlreadyDeletedMember_When_DeletingAgain_Then_ReturnsNotFoundError()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        // Act
        var second = await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        // Assert
        second.IsSuccess.Should().BeFalse();
        second.Error!.Type.Should().Be(ErrorType.NotFound);
        second.Error.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Given_NonExistentMember_When_DeletingMember_Then_ReturnsNotFoundError()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await _handler.HandleAsync(new DeleteMemberCommand(nonExistentId));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Member.NotFound");
    }

    [Fact]
    public async Task Given_ConcurrentDelete_When_DeletingMember_Then_ReturnsNotFoundError()
    {
        // Arrange
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var failing = new FailingMemberRepository(_members) { DeleteReturnsFalse = true };
        var handler = new DeleteMemberHandler(failing, new InMemoryUnitOfWork());

        // Act
        var result = await handler.HandleAsync(new DeleteMemberCommand(member.Id));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Member.NotFound");
    }
}
