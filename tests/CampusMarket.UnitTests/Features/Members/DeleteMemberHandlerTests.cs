using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Members.DeleteMember;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using Xunit;

namespace CampusMarket.UnitTests.Features.Members;

public class DeleteMemberHandlerTests
{
    private readonly InMemoryMemberRepository _members = new();
    private readonly DeleteMemberHandler _handler;

    public DeleteMemberHandlerTests()
    {
        _handler = new DeleteMemberHandler(_members, new InMemoryUnitOfWork());
    }

    [Fact]
    public async Task HandleAsync_DeletesExistingMember()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);

        var result = await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        Assert.True(result.IsSuccess);
        var stored = await _members.GetByIdAsync(member.Id);
        Assert.False(stored.IsSuccess);
        Assert.Equal("Member.NotFound", stored.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenDeletingTwice()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        var second = await _handler.HandleAsync(new DeleteMemberCommand(member.Id));

        Assert.False(second.IsSuccess);
        Assert.Equal(ErrorType.NotFound, second.Error!.Type);
        Assert.Equal("Member.NotFound", second.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenMemberDoesNotExist()
    {
        var result = await _handler.HandleAsync(new DeleteMemberCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Member.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenDeleteLosesTheRace()
    {
        var member = TestData.NewMember();
        await _members.AddAsync(member);
        var failing = new FailingMemberRepository(_members) { DeleteReturnsFalse = true };
        var handler = new DeleteMemberHandler(failing, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(new DeleteMemberCommand(member.Id));

        ResultAssert.Failed(result, ErrorType.NotFound, "Member.NotFound");
    }
}
